using System.ComponentModel.DataAnnotations;

namespace YonetimPaneli.Ayarlar;

/// <summary>
/// "Jwt" bölümünden okunur. Uygulama açılırken doğrulanır (ValidateOnStart):
/// anahtar eksik veya kısaysa uygulama hiç ayağa kalkmaz.
/// </summary>
public sealed class JwtAyarlari
{
    public const string Bolum = "Jwt";

    /// <summary>HMAC-SHA256 imza anahtarı. En az 256 bit (32 karakter) olmalı.</summary>
    [Required(ErrorMessage = "Jwt:Key tanımlanmamış. Geliştirmede user-secrets, üretimde ortam değişkeni (Jwt__Key) kullanın.")]
    [MinLength(32, ErrorMessage = "Jwt:Key en az 32 karakter olmalı (HS256 için 256 bit).")]
    public string Key { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>Erişim (access) token'ı kısa ömürlüdür; çalınsa bile zarar penceresi küçük kalır.</summary>
    [Range(1, 120)]
    public int ErisimTokenSuresiDakika { get; set; } = 15;

    /// <summary>Yenileme (refresh) token'ı her kullanımda döndürülür (rotation).</summary>
    [Range(1, 90)]
    public int YenilemeTokenSuresiGun { get; set; } = 7;
}
