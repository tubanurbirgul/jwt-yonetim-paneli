using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YonetimPaneli.Altyapi;
using YonetimPaneli.Contracts;
using YonetimPaneli.Models;
using YonetimPaneli.Services;

namespace YonetimPaneli.Controllers.Api;

/// <summary>
/// Mobil / SPA / üçüncü parti istemciler için token tabanlı kimlik doğrulama.
/// Erişim token'ı "Authorization: Bearer ..." başlığıyla gönderilir.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(IKimlikServisi kimlik) : ControllerBase
{
    [HttpPost("giris")]
    [AllowAnonymous]
    [EnableRateLimiting(HizPolitikalari.Giris)]
    [ProducesResponseType<TokenYaniti>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Giris(GirisIstegi istek, CancellationToken ct)
    {
        var sonuc = await kimlik.GirisYapAsync(istek.Email, istek.Sifre, IstemciBilgisi.Olustur(HttpContext), ct);

        return sonuc.Durum switch
        {
            GirisDurumu.Basarili => Ok(Yanit(sonuc.Tokenler!)),
            GirisDurumu.HesapKilitli => Problem(
                title: "Hesap geçici olarak kilitlendi.",
                detail: "Çok fazla hatalı deneme yapıldı. Daha sonra tekrar deneyin.",
                statusCode: StatusCodes.Status423Locked),
            _ => Problem(title: "E-posta veya şifre hatalı.", statusCode: StatusCodes.Status401Unauthorized)
        };
    }

    [HttpPost("yenile")]
    [AllowAnonymous]
    [EnableRateLimiting(HizPolitikalari.Giris)]
    [ProducesResponseType<TokenYaniti>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Yenile(YenilemeIstegi istek, CancellationToken ct)
    {
        var tokenler = await kimlik.TokenYenileAsync(istek.YenilemeTokeni, IstemciBilgisi.Olustur(HttpContext), ct);
        return tokenler is null
            ? Problem(title: "Yenileme token'ı geçersiz veya süresi dolmuş.", statusCode: StatusCodes.Status401Unauthorized)
            : Ok(Yanit(tokenler));
    }

    [HttpPost("cikis")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cikis(YenilemeIstegi istek, CancellationToken ct)
    {
        await kimlik.CikisYapAsync(istek.YenilemeTokeni, ct);
        return NoContent();
    }

    /// <summary>Tüm cihazlardaki oturumları kapatır; verilmiş erişim token'ları da anında geçersiz olur.</summary>
    [HttpPost("tum-oturumlari-kapat")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> TumOturumlariKapat(CancellationToken ct)
    {
        await kimlik.TumOturumlariKapatAsync(User.KullaniciId()!.Value, IptalNedenleri.TumOturumlarKapatildi, ct);
        return NoContent();
    }

    [HttpGet("ben")]
    [Authorize]
    [ProducesResponseType<KullaniciBilgisi>(StatusCodes.Status200OK)]
    public ActionResult<KullaniciBilgisi> Ben() => new KullaniciBilgisi(
        User.KullaniciId()!.Value,
        User.FindFirst(Talepler.Ad)?.Value ?? string.Empty,
        User.FindFirst(Talepler.Eposta)?.Value ?? string.Empty,
        User.FindFirst(Talepler.Rol)?.Value ?? string.Empty);

    private static TokenYaniti Yanit(TokenCifti t) =>
        new(t.ErisimTokeni, t.ErisimBitisUtc, t.YenilemeTokeni, t.YenilemeBitisUtc);
}
