using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using YonetimPaneli.Data;
using YonetimPaneli.Helpers;
using YonetimPaneli.Models;
using YonetimPaneli.Models.ViewModels;

namespace YonetimPaneli.Controllers;

[Authorize] // Listeyi herkes (giriş yapmış) görebilir
public class UrunController : Controller
{
    private readonly AppDbContext _db;

    public UrunController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Urun?arama=&kategoriId=&stok=&sirala=&sayfa=
    public async Task<IActionResult> Index([FromQuery] UrunFiltresi filtre, CancellationToken ct)
    {
        var sorgu = _db.Urunler.AsNoTracking().Include(u => u.Kategori).AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtre.Arama))
            sorgu = sorgu.Where(u => u.Ad.Contains(filtre.Arama));

        if (filtre.KategoriId.HasValue)
            sorgu = sorgu.Where(u => u.KategoriId == filtre.KategoriId);

        sorgu = filtre.Stok switch
        {
            "kritik" => sorgu.Where(u => u.Stok > 0 && u.Stok < Gorunum.KritikStokSiniri),
            "tukendi" => sorgu.Where(u => u.Stok == 0),
            _ => sorgu
        };

        // decimal sıralaması SQLite'ta desteklenmediği için fiyat double'a çevrilerek sıralanır
        sorgu = filtre.Sirala switch
        {
            "ad_desc" => sorgu.OrderByDescending(u => u.Ad),
            "fiyat" => sorgu.OrderBy(u => (double)u.Fiyat),
            "fiyat_desc" => sorgu.OrderByDescending(u => (double)u.Fiyat),
            "stok" => sorgu.OrderBy(u => u.Stok),
            "stok_desc" => sorgu.OrderByDescending(u => u.Stok),
            "tarih" => sorgu.OrderBy(u => u.EklenmeTarihi),
            "tarih_desc" => sorgu.OrderByDescending(u => u.EklenmeTarihi),
            _ => sorgu.OrderBy(u => u.Ad)
        };

        var toplam = await sorgu.CountAsync(ct);
        var toplamSayfa = Math.Max(1, (int)Math.Ceiling(toplam / (double)UrunFiltresi.SayfaBoyutu));
        filtre.Sayfa = Math.Clamp(filtre.Sayfa, 1, toplamSayfa);

        var model = new UrunListeViewModel
        {
            Urunler = await sorgu
                .Skip((filtre.Sayfa - 1) * UrunFiltresi.SayfaBoyutu)
                .Take(UrunFiltresi.SayfaBoyutu)
                .ToListAsync(ct),
            Kategoriler = new SelectList(
                await _db.Kategoriler.OrderBy(k => k.Ad).ToListAsync(ct), "Id", "Ad", filtre.KategoriId),
            Filtre = filtre,
            ToplamKayit = toplam,
            ToplamSayfa = toplamSayfa
        };

        return View(model);
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Ekle()
    {
        await KategorileriDoldur();
        return View(new Urun());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Ekle(Urun urun)
    {
        if (!ModelState.IsValid)
        {
            await KategorileriDoldur(urun.KategoriId);
            return View(urun);
        }

        urun.EklenmeTarihi = DateTime.Now;
        _db.Urunler.Add(urun);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{urun.Ad}\" ürünü eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var urun = await _db.Urunler.FindAsync(id);
        if (urun == null) return NotFound();

        await KategorileriDoldur(urun.KategoriId);
        return View(urun);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Duzenle(int id, Urun urun)
    {
        if (id != urun.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await KategorileriDoldur(urun.KategoriId);
            return View(urun);
        }

        var mevcut = await _db.Urunler.FindAsync(id);
        if (mevcut == null) return NotFound();

        mevcut.Ad = urun.Ad;
        mevcut.Fiyat = urun.Fiyat;
        mevcut.Stok = urun.Stok;
        mevcut.KategoriId = urun.KategoriId;
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{mevcut.Ad}\" ürünü güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var urun = await _db.Urunler.Include(u => u.Kategori)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (urun == null) return NotFound();

        return View(urun);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> SilOnay(int id)
    {
        var urun = await _db.Urunler.FindAsync(id);
        if (urun != null)
        {
            _db.Urunler.Remove(urun);
            await _db.SaveChangesAsync();
            TempData["Basari"] = $"\"{urun.Ad}\" ürünü silindi.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task KategorileriDoldur(int? seciliId = null)
    {
        ViewBag.Kategoriler = new SelectList(
            await _db.Kategoriler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", seciliId);
    }
}
