using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YonetimPaneli.Data;
using YonetimPaneli.Helpers;
using YonetimPaneli.Models.ViewModels;

namespace YonetimPaneli.Controllers;

[Authorize]
public class HomeController(AppDbContext db, TimeProvider zaman) : Controller
{
    // Dashboard: özet kartlar, grafikler ve listeler
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        // Ürün sayısı küçük bir yönetim paneli için makul; özetler bellekte hesaplanır.
        // (Ayrıca SQLite decimal toplama/sıralamayı desteklemez.)
        var urunler = await db.Urunler
            .AsNoTracking()
            .Select(u => new { u.Fiyat, u.Stok, KategoriAdi = u.Kategori!.Ad })
            .ToListAsync(ct);

        var kategoriler = await db.Kategoriler.AsNoTracking().OrderBy(k => k.Ad).Select(k => k.Ad).ToListAsync(ct);
        var simdi = zaman.GetUtcNow().UtcDateTime;

        var model = new DashboardViewModel
        {
            UrunSayisi = urunler.Count,
            KategoriSayisi = kategoriler.Count,
            KullaniciSayisi = await db.Kullanicilar.CountAsync(ct),
            AktifOturumSayisi = await db.YenilemeTokenleri
                .CountAsync(t => t.IptalTarihiUtc == null && t.BitisTarihiUtc > simdi, ct),
            ToplamStokDegeri = urunler.Sum(u => u.Fiyat * u.Stok),
            OrtalamaFiyat = urunler.Count == 0 ? 0 : urunler.Average(u => u.Fiyat),
            StokDurumu = new StokDurumOzeti(
                Yeterli: urunler.Count(u => u.Stok >= Gorunum.KritikStokSiniri),
                Kritik: urunler.Count(u => u.Stok > 0 && u.Stok < Gorunum.KritikStokSiniri),
                Tukendi: urunler.Count(u => u.Stok == 0)),
            Kategoriler = kategoriler
                .Select(ad => new KategoriOzeti(
                    ad,
                    urunler.Count(u => u.KategoriAdi == ad),
                    urunler.Where(u => u.KategoriAdi == ad).Sum(u => u.Fiyat * u.Stok)))
                .ToList(),
            DusukStokluUrunler = await db.Urunler
                .AsNoTracking()
                .Include(u => u.Kategori)
                .Where(u => u.Stok < Gorunum.KritikStokSiniri)
                .OrderBy(u => u.Stok)
                .Take(6)
                .ToListAsync(ct),
            SonEklenenUrunler = await db.Urunler
                .AsNoTracking()
                .Include(u => u.Kategori)
                .OrderByDescending(u => u.EklenmeTarihi)
                .Take(6)
                .ToListAsync(ct)
        };

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Hata() => View();

    /// <summary>404, 400 gibi gövdesiz hata kodları için (UseStatusCodePagesWithReExecute).</summary>
    [AllowAnonymous]
    public IActionResult Durum(int kod)
    {
        ViewData["Kod"] = kod;
        return View();
    }
}
