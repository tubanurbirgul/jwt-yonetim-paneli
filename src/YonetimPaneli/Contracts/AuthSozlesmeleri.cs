using System.ComponentModel.DataAnnotations;

namespace YonetimPaneli.Contracts;

public sealed record GirisIstegi(
    [Required, EmailAddress] string Email,
    [Required] string Sifre);

public sealed record YenilemeIstegi([Required] string YenilemeTokeni);

public sealed record TokenYaniti(
    string ErisimTokeni,
    DateTime ErisimTokeniBitis,
    string YenilemeTokeni,
    DateTime YenilemeTokeniBitis,
    string TokenTuru = "Bearer");

public sealed record KullaniciBilgisi(int Id, string AdSoyad, string Email, string Rol);
