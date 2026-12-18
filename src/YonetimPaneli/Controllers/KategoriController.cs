using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YonetimPaneli.Data;
using YonetimPaneli.Helpers;
using YonetimPaneli.Models;
using YonetimPaneli.Models.ViewModels;

namespace YonetimPaneli.Controllers;

[Authorize(Roles = Roller.Admin)] // Sadece Admin
public class KategoriController : Controller
{
    private readonly AppDbContext _db;

    public KategoriController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var kategoriler = await _db.Kategoriler
            .AsNoTracking()
            .Include(k => k.Urunler)
            .OrderBy(k => k.Ad)
            .ToListAsync();

        var satirlar = kategoriler
            .Select(k => new KategoriSatiri(
                k,
                k.Urunler.Count,
                k.Urunler.Sum(u => u.Fiyat * u.Stok),
                k.Urunler.Count(u => u.Stok < Gorunum.KritikStokSiniri)))
            .ToList();

        return View(satirlar);
    }

    public IActionResult Ekle() => View(new Kategori());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Kategori kategori)
    {
        if (await _db.Kategoriler.AnyAsync(k => k.Ad == kategori.Ad))
            ModelState.AddModelError(nameof(Kategori.Ad), "Bu isimde bir kategori zaten var.");

        if (!ModelState.IsValid) return View(kategori);

        _db.Kategoriler.Add(kategori);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{kategori.Ad}\" kategorisi eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var kategori = await _db.Kategoriler.FindAsync(id);
        if (kategori == null) return NotFound();
        return View(kategori);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, Kategori kategori)
    {
        if (id != kategori.Id) return BadRequest();

        if (await _db.Kategoriler.AnyAsync(k => k.Ad == kategori.Ad && k.Id != id))
            ModelState.AddModelError(nameof(Kategori.Ad), "Bu isimde bir kategori zaten var.");

        if (!ModelState.IsValid) return View(kategori);

        var mevcut = await _db.Kategoriler.FindAsync(id);
        if (mevcut == null) return NotFound();

        mevcut.Ad = kategori.Ad;
        mevcut.Aciklama = kategori.Aciklama;
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{mevcut.Ad}\" kategorisi güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Sil(int id)
    {
        var kategori = await _db.Kategoriler.Include(k => k.Urunler)
            .FirstOrDefaultAsync(k => k.Id == id);
        if (kategori == null) return NotFound();
        return View(kategori);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var kategori = await _db.Kategoriler.Include(k => k.Urunler)
            .FirstOrDefaultAsync(k => k.Id == id);
        if (kategori == null) return RedirectToAction(nameof(Index));

        if (kategori.Urunler.Any())
        {
            TempData["Hata"] = $"\"{kategori.Ad}\" kategorisinde ürün olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Kategoriler.Remove(kategori);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{kategori.Ad}\" kategorisi silindi.";
        return RedirectToAction(nameof(Index));
    }
}
