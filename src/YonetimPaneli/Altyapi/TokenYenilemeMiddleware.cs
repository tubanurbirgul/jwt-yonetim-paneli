using YonetimPaneli.Services;

namespace YonetimPaneli.Altyapi;

/// <summary>
/// Sessiz token yenileme (MVC). Erişim çerezinin süresi dolup tarayıcı onu sildiğinde,
/// yenileme çerezi hâlâ varsa kullanıcıyı giriş sayfasına atmadan yeni bir token çifti üretir.
/// API istemcileri bunun yerine açıkça POST /api/auth/yenile çağırır.
/// </summary>
public sealed class TokenYenilemeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IKimlikServisi kimlik)
    {
        if (!context.Request.Path.StartsWithSegments("/api") &&
            !context.Request.Cookies.ContainsKey(KimlikCerezleri.Erisim) &&
            context.Request.Cookies.TryGetValue(KimlikCerezleri.Yenileme, out var yenilemeTokeni) &&
            !string.IsNullOrEmpty(yenilemeTokeni))
        {
            var tokenler = await kimlik.TokenYenileAsync(
                yenilemeTokeni, IstemciBilgisi.Olustur(context), context.RequestAborted);

            if (tokenler is null)
            {
                KimlikCerezleri.Temizle(context);
            }
            else
            {
                KimlikCerezleri.Yaz(context, tokenler);
                context.Items[KimlikCerezleri.YenilenenTokenAnahtari] = tokenler.ErisimTokeni;
            }
        }

        await next(context);
    }
}
