using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YonetimPaneli.Contracts;
using YonetimPaneli.Data;
using YonetimPaneli.Models;

namespace YonetimPaneli.Controllers.Api;

[ApiController]
[Route("api/urunler")]
[Authorize]
public sealed class UrunlerController(AppDbContext db) : ControllerBase
{
    private const int MaksimumSayfaBoyutu = 100;

    [HttpGet]
    [ProducesResponseType<SayfaliSonuc<UrunDto>>(StatusCodes.Status200OK)]
    public async Task<SayfaliSonuc<UrunDto>> Listele(
        string? arama, int? kategoriId, int sayfa = 1, int sayfaBoyutu = 20, CancellationToken ct = default)
    {
        sayfa = Math.Max(sayfa, 1);
        sayfaBoyutu = Math.Clamp(sayfaBoyutu, 1, MaksimumSayfaBoyutu);

        var sorgu = db.Urunler.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(arama)) sorgu = sorgu.Where(u => u.Ad.Contains(arama));
        if (kategoriId.HasValue) sorgu = sorgu.Where(u => u.KategoriId == kategoriId);

        var toplam = await sorgu.CountAsync(ct);
        var ogeler = await sorgu
            .OrderBy(u => u.Ad)
            .Skip((sayfa - 1) * sayfaBoyutu)
            .Take(sayfaBoyutu)
            .Select(u => new UrunDto(u.Id, u.Ad, u.Fiyat, u.Stok, u.KategoriId, u.Kategori!.Ad, u.EklenmeTarihi))
            .ToListAsync(ct);

        return new SayfaliSonuc<UrunDto>(ogeler, sayfa, sayfaBoyutu, toplam);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<UrunDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UrunDto>> Getir(int id, CancellationToken ct)
    {
        var urun = await db.Urunler.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UrunDto(u.Id, u.Ad, u.Fiyat, u.Stok, u.KategoriId, u.Kategori!.Ad, u.EklenmeTarihi))
            .FirstOrDefaultAsync(ct);

        if (urun is null) return NotFound();
        return urun;
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin)]
    [ProducesResponseType<UrunDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Ekle(UrunKaydetIstegi istek, CancellationToken ct)
    {
        if (!await db.Kategoriler.AnyAsync(k => k.Id == istek.KategoriId, ct))
            return KategoriBulunamadi();

        var urun = new Urun
        {
            Ad = istek.Ad.Trim(),
            Fiyat = istek.Fiyat,
            Stok = istek.Stok,
            KategoriId = istek.KategoriId,
            EklenmeTarihi = DateTime.Now
        };
        db.Urunler.Add(urun);
        await db.SaveChangesAsync(ct);

        var kategoriAdi = await db.Kategoriler.Where(k => k.Id == urun.KategoriId).Select(k => k.Ad).FirstAsync(ct);
        var dto = new UrunDto(urun.Id, urun.Ad, urun.Fiyat, urun.Stok, urun.KategoriId, kategoriAdi, urun.EklenmeTarihi);
        return CreatedAtAction(nameof(Getir), new { id = urun.Id }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roller.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Guncelle(int id, UrunKaydetIstegi istek, CancellationToken ct)
    {
        var urun = await db.Urunler.FindAsync([id], ct);
        if (urun is null) return NotFound();

        if (!await db.Kategoriler.AnyAsync(k => k.Id == istek.KategoriId, ct))
            return KategoriBulunamadi();

        urun.Ad = istek.Ad.Trim();
        urun.Fiyat = istek.Fiyat;
        urun.Stok = istek.Stok;
        urun.KategoriId = istek.KategoriId;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roller.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Sil(int id, CancellationToken ct)
    {
        var silinen = await db.Urunler.Where(u => u.Id == id).ExecuteDeleteAsync(ct);
        return silinen == 0 ? NotFound() : NoContent();
    }

    private IActionResult KategoriBulunamadi()
    {
        ModelState.AddModelError(nameof(UrunKaydetIstegi.KategoriId), "Kategori bulunamadı.");
        return ValidationProblem(ModelState);
    }
}
