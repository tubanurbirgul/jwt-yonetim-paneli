using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YonetimPaneli.Altyapi;
using YonetimPaneli.Data;
using YonetimPaneli.Models;
using YonetimPaneli.Models.ViewModels;
using YonetimPaneli.Services;

namespace YonetimPaneli.Controllers;

[Authorize(Roles = Roller.Admin)] // Sadece Admin
public class KullaniciController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<Kullanici> _hasher;
    private readonly IKimlikServisi _kimlik;
    private readonly IOturumDogrulayici _oturumDogrulayici;

    public KullaniciController(AppDbContext db, IPasswordHasher<Kullanici> hasher,
        IKimlikServisi kimlik, IOturumDogrulayici oturumDogrulayici)
    {
        _db = db;
        _hasher = hasher;
        _kimlik = kimlik;
        _oturumDogrulayici = oturumDogrulayici;
    }

    public async Task<IActionResult> Index()
    {
        var simdi = DateTime.UtcNow;
        var kullanicilar = await _db.Kullanicilar
            .AsNoTracking()
            .OrderBy(k => k.AdSoyad)
            .ToListAsync();

        // Kullanıcı başına açık oturum (aktif refresh token) sayısı
        var oturumlar = await _db.YenilemeTokenleri
            .Where(t => t.IptalTarihiUtc == null && t.BitisTarihiUtc > simdi)
            .GroupBy(t => t.KullaniciId)
            .Select(g => new { KullaniciId = g.Key, Sayi = g.Count() })
            .ToDictionaryAsync(x => x.KullaniciId, x => x.Sayi);

        var satirlar = kullanicilar
            .Select(k => new KullaniciSatiri(
                k,
                oturumlar.GetValueOrDefault(k.Id),
                k.KilitBitisTarihiUtc > simdi))
            .ToList();

        return View(satirlar);
    }

    public IActionResult Ekle() => View(new KullaniciEkleViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(KullaniciEkleViewModel model)
    {
        if (model.Rol != Roller.Admin && model.Rol != Roller.Kullanici)
            ModelState.AddModelError(nameof(model.Rol), "Geçersiz rol.");

        model.Email = KimlikServisi.EpostaNormallestir(model.Email ?? string.Empty);

        if (await _db.Kullanicilar.AnyAsync(k => k.Email == model.Email))
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta zaten kayıtlı.");

        if (!ModelState.IsValid) return View(model);

        var kullanici = new Kullanici
        {
            AdSoyad = model.AdSoyad,
            Email = model.Email,
            Rol = model.Rol,
            KayitTarihi = DateTime.Now
        };
        kullanici.SifreHash = _hasher.HashPassword(kullanici, model.Sifre);

        _db.Kullanicilar.Add(kullanici);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"{kullanici.AdSoyad} kullanıcısı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        // Giriş yapan admin kendini silemesin
        if (User.KullaniciId() == id)
        {
            TempData["Hata"] = "Kendi hesabınızı silemezsiniz.";
            return RedirectToAction(nameof(Index));
        }

        var kullanici = await _db.Kullanicilar.FindAsync(id);
        if (kullanici == null) return RedirectToAction(nameof(Index));

        // Sistemde en az bir admin kalmalı
        if (kullanici.Rol == Roller.Admin &&
            await _db.Kullanicilar.CountAsync(k => k.Rol == Roller.Admin) <= 1)
        {
            TempData["Hata"] = "Sistemdeki son admin silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Kullanicilar.Remove(kullanici); // yenileme token'ları cascade ile silinir
        await _db.SaveChangesAsync();
        _oturumDogrulayici.OnbellegiTemizle(id); // açık erişim token'ları da anında geçersiz olsun

        TempData["Basari"] = $"{kullanici.AdSoyad} kullanıcısı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Kullanıcının tüm cihazlardaki oturumlarını sonlandırır (ör. hesabı ele geçirildiyse)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OturumlariSonlandir(int id, CancellationToken ct)
    {
        var kullanici = await _db.Kullanicilar.FindAsync([id], ct);
        if (kullanici == null) return NotFound();

        await _kimlik.TumOturumlariKapatAsync(id, IptalNedenleri.AdminKapatti, ct);

        if (User.KullaniciId() == id)
        {
            KimlikCerezleri.Temizle(HttpContext);
            return RedirectToAction("Giris", "Hesap");
        }

        TempData["Basari"] = $"{kullanici.AdSoyad} kullanıcısının tüm oturumları sonlandırıldı.";
        return RedirectToAction(nameof(Index));
    }
}
