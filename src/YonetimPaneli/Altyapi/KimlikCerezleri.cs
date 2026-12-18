using YonetimPaneli.Services;

namespace YonetimPaneli.Altyapi;

/// <summary>
/// MVC tarafında token'lar tarayıcıda HttpOnly çerezlerde tutulur:
/// JavaScript erişemez (XSS ile çalınamaz), SameSite=Strict ile CSRF'e karşı korunur.
/// </summary>
public static class KimlikCerezleri
{
    public const string Erisim = "jwt";
    public const string Yenileme = "yenileme";

    /// <summary>Middleware'in yenilediği token'ı aynı istek içinde JwtBearer'a aktarmak için.</summary>
    public const string YenilenenTokenAnahtari = "YonetimPaneli.YenilenenErisimTokeni";

    public static void Yaz(HttpContext context, TokenCifti tokenler)
    {
        context.Response.Cookies.Append(Erisim, tokenler.ErisimTokeni, Secenekler(context, tokenler.ErisimBitisUtc));
        context.Response.Cookies.Append(Yenileme, tokenler.YenilemeTokeni, Secenekler(context, tokenler.YenilemeBitisUtc));
    }

    public static void Temizle(HttpContext context)
    {
        context.Response.Cookies.Delete(Erisim, Secenekler(context, null));
        context.Response.Cookies.Delete(Yenileme, Secenekler(context, null));
    }

    private static CookieOptions Secenekler(HttpContext context, DateTime? bitisUtc) => new()
    {
        HttpOnly = true,
        Secure = context.Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true,
        Expires = bitisUtc is null ? null : new DateTimeOffset(bitisUtc.Value, TimeSpan.Zero)
    };
}
