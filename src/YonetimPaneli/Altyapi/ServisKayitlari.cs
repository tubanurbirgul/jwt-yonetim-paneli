using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using YonetimPaneli.Ayarlar;
using YonetimPaneli.Data;
using YonetimPaneli.Models;
using YonetimPaneli.Services;

namespace YonetimPaneli.Altyapi;

public static class ServisKayitlari
{
    /// <summary>
    /// "Veritabani:Saglayici" ayarına göre SQL Server (varsayılan) veya SQLite kullanır.
    /// SQLite, kurulumsuz denemek ve testler içindir.
    /// </summary>
    public static IServiceCollection AddVeritabani(this IServiceCollection services)
    {
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var baglanti = config.GetConnectionString("Varsayilan")
                ?? throw new InvalidOperationException("ConnectionStrings:Varsayilan tanımlanmamış.");

            if (string.Equals(config["Veritabani:Saglayici"], "Sqlite", StringComparison.OrdinalIgnoreCase))
                options.UseSqlite(baglanti);
            else
                options.UseSqlServer(baglanti);
        });

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("veritabani");
        return services;
    }

    public static IServiceCollection AddKimlikDogrulama(this IServiceCollection services)
    {
        services.AddOptions<JwtAyarlari>()
            .BindConfiguration(JwtAyarlari.Bolum)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<GuvenlikAyarlari>()
            .BindConfiguration(GuvenlikAyarlari.Bolum)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IPasswordHasher<Kullanici>, PasswordHasher<Kullanici>>();
        services.AddSingleton<ITokenServisi, TokenServisi>();
        services.AddScoped<IKimlikServisi, KimlikServisi>();
        services.AddScoped<IOturumDogrulayici, OturumDogrulayici>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtAyarlari>>((options, jwt) =>
            {
                var ayar = jwt.Value;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = ayar.Issuer,
                    ValidAudience = ayar.Audience,
                    IssuerSigningKey = TokenServisi.ImzaAnahtari(ayar.Key),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = Talepler.Ad,
                    RoleClaimType = Talepler.Rol,
                    ClockSkew = TimeSpan.Zero
                };
                options.Events = JwtOlaylari();
            });

        // Varsayılan olarak her uç giriş gerektirir ("secure by default").
        // Açık olması gerekenler [AllowAnonymous] ile işaretlenir.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    public static IServiceCollection AddHizSinirlama(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(HizPolitikalari.Giris, context =>
            {
                var limit = context.RequestServices
                    .GetRequiredService<IOptions<GuvenlikAyarlari>>().Value.GirisIstekSiniriDakikaBasina;

                return RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limit,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
            });

            options.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                await context.HttpContext.Response.WriteAsync(
                    "Çok fazla deneme yaptınız. Lütfen bir dakika sonra tekrar deneyin.", ct);
            };
        });

        return services;
    }

    private static bool ApiIstegiMi(HttpContext context) => context.Request.Path.StartsWithSegments("/api");

    private static JwtBearerEvents JwtOlaylari() => new()
    {
        // API: token yalnızca "Authorization: Bearer" başlığından okunur (çerez kabul edilmez → CSRF yüzeyi yok).
        // MVC: token HttpOnly çerezden (veya az önce yenilendiyse HttpContext.Items'tan) okunur.
        OnMessageReceived = context =>
        {
            if (!ApiIstegiMi(context.HttpContext))
            {
                context.Token =
                    context.HttpContext.Items[KimlikCerezleri.YenilenenTokenAnahtari] as string
                    ?? context.Request.Cookies[KimlikCerezleri.Erisim];
            }
            return Task.CompletedTask;
        },

        // İmza ve süre geçerli olsa bile, güvenlik damgası değiştiyse token reddedilir.
        OnTokenValidated = async context =>
        {
            var kullaniciId = context.Principal?.KullaniciId();
            var damga = context.Principal?.FindFirst(Talepler.GuvenlikDamgasi)?.Value;
            var dogrulayici = context.HttpContext.RequestServices.GetRequiredService<IOturumDogrulayici>();

            if (kullaniciId is null || damga is null ||
                !await dogrulayici.GecerliMiAsync(kullaniciId.Value, damga, context.HttpContext.RequestAborted))
            {
                context.Fail("Oturum geçersiz kılınmış.");
            }
        },

        // API'de standart 401; MVC'de geçersiz çerezi temizleyip giriş sayfasına yönlendir.
        OnChallenge = context =>
        {
            if (ApiIstegiMi(context.HttpContext)) return Task.CompletedTask;

            context.HandleResponse();
            if (context.AuthenticateFailure is not null)
                context.Response.Cookies.Delete(KimlikCerezleri.Erisim);

            var donusUrl = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
            context.Response.Redirect("/Hesap/Giris?donusUrl=" + Uri.EscapeDataString(donusUrl));
            return Task.CompletedTask;
        },

        // API'de standart 403; MVC'de bilgilendirme sayfası.
        OnForbidden = context =>
        {
            if (!ApiIstegiMi(context.HttpContext))
                context.Response.Redirect("/Hesap/YetkisizErisim");
            return Task.CompletedTask;
        }
    };
}
