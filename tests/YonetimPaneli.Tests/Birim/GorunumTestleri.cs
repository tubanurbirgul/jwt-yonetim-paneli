using YonetimPaneli.Helpers;

namespace YonetimPaneli.Tests.Birim;

public class GorunumTestleri
{
    [Theory]
    [InlineData("Ayşe Yılmaz", "AY")]
    [InlineData("ismail inan", "İİ")]
    [InlineData("Sistem Yöneticisi", "SY")]
    [InlineData("Tek", "T")]
    [InlineData("  ", "?")]
    public void Bas_harfler_turkce_kurallarla_buyutulur(string ad, string beklenen)
    {
        Assert.Equal(beklenen, Gorunum.BasHarfler(ad));
    }

    [Theory]
    [InlineData(0, "ton-kirmizi", "Tükendi")]
    [InlineData(3, "ton-turuncu", "Kritik")]
    [InlineData(5, "ton-yesil", "Stokta")]
    public void Stok_durumu_esiklere_gore_belirlenir(int stok, string sinif, string metin)
    {
        Assert.Equal(sinif, Gorunum.StokEtiketSinifi(stok));
        Assert.Equal(metin, Gorunum.StokMetni(stok));
    }

    [Theory]
    [InlineData(0, "yuzde-0")]
    [InlineData(1, "yuzde-10")]
    [InlineData(25, "yuzde-50")]
    [InlineData(500, "yuzde-100")]
    public void Stok_cubugu_yuzdesi_hesaplanir(int stok, string beklenen)
    {
        Assert.Equal(beklenen, Gorunum.StokYuzdeSinifi(stok));
    }
}
