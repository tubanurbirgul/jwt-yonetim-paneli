using YonetimPaneli.Models;

namespace YonetimPaneli.Services;

public interface IKimlikServisi
{
    Task<GirisSonucu> GirisYapAsync(string email, string sifre, IstemciBilgisi istemci, CancellationToken ct = default);

    /// <summary>
    /// Yenileme token'ını döndürür (rotation): eskisi iptal edilir, yeni çift üretilir.
    /// Daha önce kullanılmış bir token gelirse tüm aile iptal edilir ve null döner.
    /// </summary>
    Task<TokenCifti?> TokenYenileAsync(string yenilemeTokeni, IstemciBilgisi istemci, CancellationToken ct = default);

    Task CikisYapAsync(string? yenilemeTokeni, CancellationToken ct = default);

    Task<IReadOnlyList<YenilemeTokeni>> AktifOturumlarAsync(int kullaniciId, CancellationToken ct = default);

    Task<Guid?> AileIdBulAsync(string? yenilemeTokeni, CancellationToken ct = default);

    Task<bool> OturumuKapatAsync(int kullaniciId, Guid aileId, CancellationToken ct = default);

    /// <summary>Tüm yenileme token'larını iptal eder ve güvenlik damgasını değiştirir.</summary>
    Task TumOturumlariKapatAsync(int kullaniciId, string neden, CancellationToken ct = default);
}

public enum GirisDurumu
{
    Basarili,
    HataliBilgi,
    HesapKilitli
}

public sealed record GirisSonucu(GirisDurumu Durum, TokenCifti? Tokenler = null, DateTime? KilitBitisUtc = null)
{
    public static GirisSonucu Hatali { get; } = new(GirisDurumu.HataliBilgi);
    public static GirisSonucu Kilitli(DateTime? bitis) => new(GirisDurumu.HesapKilitli, KilitBitisUtc: bitis);
    public static GirisSonucu Basarili(TokenCifti tokenler) => new(GirisDurumu.Basarili, tokenler);
}

public sealed record TokenCifti(
    string ErisimTokeni,
    DateTime ErisimBitisUtc,
    string YenilemeTokeni,
    DateTime YenilemeBitisUtc);

public sealed record IstemciBilgisi(string? Ip, string? CihazBilgisi)
{
    public static IstemciBilgisi Olustur(HttpContext context) => new(
        context.Connection.RemoteIpAddress?.ToString(),
        context.Request.Headers.UserAgent.ToString());
}
