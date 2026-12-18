using System.ComponentModel.DataAnnotations;

namespace YonetimPaneli.Ayarlar;

public sealed class GuvenlikAyarlari
{
    public const string Bolum = "Guvenlik";

    /// <summary>Bu kadar hatalı şifre denemesinden sonra hesap geçici olarak kilitlenir.</summary>
    [Range(1, 50)]
    public int MaksimumBasarisizGiris { get; set; } = 5;

    [Range(1, 1440)]
    public int KilitSuresiDakika { get; set; } = 15;

    /// <summary>Aynı IP'den dakikada izin verilen giriş / token yenileme isteği (brute-force koruması).</summary>
    [Range(1, 100_000)]
    public int GirisIstekSiniriDakikaBasina { get; set; } = 10;

    /// <summary>
    /// Döndürülmüş (kullanılmış) bir yenileme token'ı bu süre içinde tekrar gelirse
    /// eş zamanlı istek kabul edilir; süre geçtikten sonra gelirse token çalınmış sayılır
    /// ve tüm oturum ailesi iptal edilir.
    /// </summary>
    [Range(0, 300)]
    public int YenilemeToleransiSaniye { get; set; } = 10;
}
