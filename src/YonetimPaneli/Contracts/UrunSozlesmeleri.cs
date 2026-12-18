using System.ComponentModel.DataAnnotations;

namespace YonetimPaneli.Contracts;

public sealed record UrunDto(
    int Id,
    string Ad,
    decimal Fiyat,
    int Stok,
    int KategoriId,
    string? KategoriAdi,
    DateTime EklenmeTarihi);

public sealed record UrunKaydetIstegi(
    [Required, StringLength(100)] string Ad,
    [Range(0, 1_000_000)] decimal Fiyat,
    [Range(0, 100_000)] int Stok,
    [Range(1, int.MaxValue)] int KategoriId);

public sealed record SayfaliSonuc<T>(IReadOnlyList<T> Ogeler, int Sayfa, int SayfaBoyutu, int ToplamKayit)
{
    public int ToplamSayfa => SayfaBoyutu == 0 ? 0 : (int)Math.Ceiling(ToplamKayit / (double)SayfaBoyutu);
}
