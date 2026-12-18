using YonetimPaneli.Models;

namespace YonetimPaneli.Services;

public interface ITokenServisi
{
    /// <summary>Kısa ömürlü, imzalı JWT erişim token'ı üretir.</summary>
    ErisimTokeni ErisimTokeniUret(Kullanici kullanici);

    /// <summary>512 bit kriptografik rastgele, opak yenileme token'ı üretir.</summary>
    string YenilemeTokeniUret();

    /// <summary>Token'ın veritabanında saklanacak SHA-256 özetini (hex) döndürür.</summary>
    string Hashle(string token);
}

public sealed record ErisimTokeni(string Deger, DateTime BitisUtc);
