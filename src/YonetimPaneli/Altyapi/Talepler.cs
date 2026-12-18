using System.Security.Claims;

namespace YonetimPaneli.Altyapi;

/// <summary>Token içindeki talep (claim) adları. Kısa, standart JWT adları kullanılır.</summary>
public static class Talepler
{
    public const string Id = "sub";
    public const string Ad = "name";
    public const string Eposta = "email";
    public const string Rol = "role";
    public const string GuvenlikDamgasi = "sstamp";
}

public static class ClaimsPrincipalUzantilari
{
    public static int? KullaniciId(this ClaimsPrincipal kullanici) =>
        int.TryParse(kullanici.FindFirst(Talepler.Id)?.Value, out var id) ? id : null;
}
