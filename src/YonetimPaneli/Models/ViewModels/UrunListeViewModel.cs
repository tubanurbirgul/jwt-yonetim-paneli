using Microsoft.AspNetCore.Mvc.Rendering;

namespace YonetimPaneli.Models.ViewModels;

public class UrunListeViewModel
{
    public List<Urun> Urunler { get; init; } = new();
    public SelectList Kategoriler { get; init; } = new(Array.Empty<Kategori>());
    public UrunFiltresi Filtre { get; init; } = new();
    public int ToplamKayit { get; init; }
    public int ToplamSayfa { get; init; }
    public int IlkKayit => ToplamKayit == 0 ? 0 : (Filtre.Sayfa - 1) * UrunFiltresi.SayfaBoyutu + 1;
    public int SonKayit => Math.Min(Filtre.Sayfa * UrunFiltresi.SayfaBoyutu, ToplamKayit);
    public SelectList StokSecenekleri => new(
        new[] { new { Deger = "kritik", Ad = "Kritik stok" }, new { Deger = "tukendi", Ad = "Tükenenler" } },
        "Deger", "Ad", Filtre.Stok);

    public bool FiltreVar => !string.IsNullOrWhiteSpace(Filtre.Arama) || Filtre.KategoriId.HasValue || !string.IsNullOrEmpty(Filtre.Stok);
}

/// <summary>Sorgu dizesinden bağlanan liste parametreleri (?arama=&amp;kategoriId=&amp;stok=&amp;sirala=&amp;sayfa=).</summary>
public class UrunFiltresi
{
    public const int SayfaBoyutu = 10;

    public string? Arama { get; set; }
    public int? KategoriId { get; set; }
    /// <summary>"kritik" veya "tukendi"</summary>
    public string? Stok { get; set; }
    /// <summary>ad, ad_desc, fiyat, fiyat_desc, stok, stok_desc, tarih, tarih_desc</summary>
    public string? Sirala { get; set; }
    public int Sayfa { get; set; } = 1;

    /// <summary>Sayfa bağlantıları için mevcut filtreleri koruyan rota değerleri.</summary>
    public Dictionary<string, string> RotaDegerleri(int? sayfa = null, string? sirala = null)
    {
        var degerler = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(Arama)) degerler["arama"] = Arama;
        if (KategoriId.HasValue) degerler["kategoriId"] = KategoriId.Value.ToString();
        if (!string.IsNullOrEmpty(Stok)) degerler["stok"] = Stok;
        var siralama = sirala ?? Sirala;
        if (!string.IsNullOrEmpty(siralama)) degerler["sirala"] = siralama;
        var hedefSayfa = sayfa ?? Sayfa;
        if (hedefSayfa > 1) degerler["sayfa"] = hedefSayfa.ToString();
        return degerler;
    }

    /// <summary>Sütun başlığına tıklanınca: aynı sütunsa yönü çevir, değilse artan sırala.</summary>
    public string SiralamaIcin(string sutun) => Sirala == sutun ? sutun + "_desc" : sutun;

    public bool SiraliMi(string sutun) => Sirala == sutun || Sirala == sutun + "_desc" || (Sirala is null && sutun == "ad");
    public bool AzalanMi => Sirala?.EndsWith("_desc") == true;
}

/// <summary>Sıralanabilir tablo başlığı partial'ının modeli.</summary>
public record SiralamaBasligi(UrunFiltresi Filtre, string Sutun, string Baslik);
