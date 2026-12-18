namespace YonetimPaneli.Models;

/// <summary>
/// Refresh token kaydı. Ham token veritabanında TUTULMAZ, yalnızca SHA-256 özeti saklanır;
/// veritabanı sızsa bile token'lar kullanılamaz.
/// Aynı girişten türeyen tüm token'lar aynı <see cref="AileId"/>'yi paylaşır (token ailesi).
/// </summary>
public class YenilemeTokeni
{
    public long Id { get; set; }

    public int KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public Guid AileId { get; set; }

    public DateTime OlusturmaTarihiUtc { get; set; }
    public DateTime BitisTarihiUtc { get; set; }

    public DateTime? IptalTarihiUtc { get; set; }
    public string? IptalNedeni { get; set; }

    /// <summary>Bu token döndürüldüğünde yerine üretilen token'ın özeti (denetim izi için).</summary>
    public string? YerineGelenTokenHash { get; set; }

    public string? OlusturanIp { get; set; }
    public string? CihazBilgisi { get; set; }

    public bool AktifMi(DateTime simdiUtc) => IptalTarihiUtc is null && BitisTarihiUtc > simdiUtc;
}

public static class IptalNedenleri
{
    public const string Yenilendi = "Yenilendi";
    public const string CikisYapildi = "CikisYapildi";
    public const string TekrarKullanim = "TekrarKullanimTespitEdildi";
    public const string KullaniciKapatti = "KullaniciKapatti";
    public const string TumOturumlarKapatildi = "TumOturumlarKapatildi";
    public const string AdminKapatti = "AdminKapatti";
}
