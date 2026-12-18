using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.WebEncoders;
using YonetimPaneli.Altyapi;
using YonetimPaneli.Data;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.AddControllersWithViews();

// Türkçe karakterler HTML'de &#x15F; gibi kodlanmasın (XSS koruması aynen devam eder)
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddProblemDetails();

// X-Frame-Options başlığını GuvenlikBasliklariMiddleware (DENY) yönetir
builder.Services.AddAntiforgery(o => o.SuppressXFrameOptionsHeader = true);
builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddVeritabani();      // EF Core (SQL Server / SQLite) + sağlık kontrolü
builder.Services.AddKimlikDogrulama(); // JWT, refresh token, güvenlik damgası, yetkilendirme
builder.Services.AddHizSinirlama();    // brute-force koruması

var app = builder.Build();

await DbSeeder.VeritabaniniHazirlaAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    // API hataları ProblemDetails (JSON), sayfa hataları hata sayfası olarak döner
    app.UseWhen(c => c.Request.Path.StartsWithSegments("/api"), api => api.UseExceptionHandler());
    app.UseWhen(c => !c.Request.Path.StartsWithSegments("/api"), mvc => mvc.UseExceptionHandler("/Home/Hata"));
    app.UseHsts();
}

// Sayfa isteklerinde gövdesiz 404/400 gibi yanıtlar için şık bir durum sayfası (API etkilenmez)
app.UseWhen(c => !c.Request.Path.StartsWithSegments("/api"),
    mvc => mvc.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}"));

app.UseMiddleware<GuvenlikBasliklariMiddleware>();

// Form verilerinde ondalık ayırıcı nokta olsun (fiyat alanı için)
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
    SupportedCultures = [CultureInfo.InvariantCulture],
    SupportedUICultures = [CultureInfo.InvariantCulture]
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();

app.UseMiddleware<TokenYenilemeMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
    app.MapOpenApi().AllowAnonymous(); // /openapi/v1.json

app.MapHealthChecks("/saglik").AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

await app.RunAsync();

// Entegrasyon testlerinde WebApplicationFactory<Program> için
public partial class Program { }
