namespace YonetimPaneli.Models.ViewModels;

public class DashboardViewModel
{
    public int UrunSayisi { get; set; }
    public int KategoriSayisi { get; set; }
    public int KullaniciSayisi { get; set; }
    public int AktifOturumSayisi { get; set; }
    public decimal ToplamStokDegeri { get; set; }
    public decimal OrtalamaFiyat { get; set; }
    public StokDurumOzeti StokDurumu { get; set; } = new(0, 0, 0);
    public List<KategoriOzeti> Kategoriler { get; set; } = new();
    public List<Urun> DusukStokluUrunler { get; set; } = new();
    public List<Urun> SonEklenenUrunler { get; set; } = new();
}

/// <summary>Grafik için kategori bazlı özet (JSON olarak sayfaya gömülür).</summary>
public record KategoriOzeti(string Ad, int UrunSayisi, decimal StokDegeri);

public record StokDurumOzeti(int Yeterli, int Kritik, int Tukendi);
