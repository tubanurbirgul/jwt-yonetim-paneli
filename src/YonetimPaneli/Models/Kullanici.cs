using System.ComponentModel.DataAnnotations;

namespace YonetimPaneli.Models;

public class Kullanici
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    // Şifre düz metin olarak değil, PBKDF2 ile hash'lenmiş olarak saklanır
    public string SifreHash { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Rol { get; set; } = Roller.Kullanici;

    [Display(Name = "Kayıt Tarihi")]
    public DateTime KayitTarihi { get; set; } = DateTime.Now;

    /// <summary>
    /// Token'lara "sstamp" talebi olarak yazılır. Değiştirildiğinde (tüm oturumları kapat,
    /// kullanıcı silme vb.) daha önce verilmiş bütün erişim token'ları geçersiz olur.
    /// </summary>
    public string GuvenlikDamgasi { get; set; } = YeniDamga();

    public int BasarisizGirisSayisi { get; set; }

    public DateTime? KilitBitisTarihiUtc { get; set; }

    public ICollection<YenilemeTokeni> YenilemeTokenleri { get; set; } = new List<YenilemeTokeni>();

    public static string YeniDamga() => Guid.NewGuid().ToString("N");
}

public static class Roller
{
    public const string Admin = "Admin";
    public const string Kullanici = "Kullanici";
}
