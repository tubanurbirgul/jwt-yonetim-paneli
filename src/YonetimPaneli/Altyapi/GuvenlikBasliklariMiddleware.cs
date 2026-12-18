namespace YonetimPaneli.Altyapi;

/// <summary>
/// Tarayıcı tarafı güvenlik başlıkları. Tüm kütüphaneler wwwroot/lib altında barındırıldığı için
/// CSP yalnızca kendi kaynağa ('self') izin verir; satır içi script ve stil de çalışmaz.
/// Bu yüzden view'larda onclick/onsubmit veya style="" yoktur, davranışlar site.js'tedir.
/// </summary>
public sealed class GuvenlikBasliklariMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _csp;

    public GuvenlikBasliklariMiddleware(RequestDelegate next, IWebHostEnvironment ortam)
    {
        _next = next;

        // Geliştirmede Hot Reload'un websocket bağlantısına izin ver
        var baglanti = ortam.IsDevelopment() ? "'self' ws: wss:" : "'self'";

        _csp = string.Join("; ",
            "default-src 'self'",
            "script-src 'self'",
            "style-src 'self'",
            "font-src 'self'",
            "img-src 'self' data:",
            $"connect-src {baglanti}",
            "frame-ancestors 'none'",
            "form-action 'self'",
            "base-uri 'self'",
            "object-src 'none'");
    }

    public Task InvokeAsync(HttpContext context)
    {
        var basliklar = context.Response.Headers;
        basliklar["X-Content-Type-Options"] = "nosniff";
        basliklar["X-Frame-Options"] = "DENY";
        basliklar["Referrer-Policy"] = "strict-origin-when-cross-origin";
        basliklar["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        basliklar["Cross-Origin-Opener-Policy"] = "same-origin";
        basliklar["Content-Security-Policy"] = _csp;

        return _next(context);
    }
}
