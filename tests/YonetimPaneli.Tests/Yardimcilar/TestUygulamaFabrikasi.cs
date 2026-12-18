using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace YonetimPaneli.Tests.Yardimcilar;

/// <summary>
/// Uygulamayı gerçek pipeline'ı ile (middleware, JWT, rate limit, MVC) bellekte ayağa kaldırır.
/// Her fabrika kendi geçici SQLite veritabanını kullanır; SQL Server gerekmez.
/// </summary>
public class TestUygulamaFabrikasi : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@panel.com";
    public const string AdminSifre = "Admin123!";
    public const string KullaniciEmail = "kullanici@panel.com";
    public const string KullaniciSifre = "Kullanici123!";

    private readonly string _veritabaniYolu =
        Path.Combine(Path.GetTempPath(), $"yonetimpaneli-test-{Guid.NewGuid():N}.db");

    public int GirisSiniri { get; init; } = 10_000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Veritabani:Saglayici"] = "Sqlite",
                ["ConnectionStrings:Varsayilan"] = $"Data Source={_veritabaniYolu}",
                ["Jwt:Key"] = "entegrasyon-testi-icin-en-az-32-karakterlik-anahtar",
                ["Seed:DemoVerisi"] = "true",
                ["Guvenlik:GirisIstekSiniriDakikaBasina"] = GirisSiniri.ToString(),
                ["Guvenlik:YenilemeToleransiSaniye"] = "0"
            });
        });
    }

    public HttpClient IstemciOlustur(bool cerezleriYonet = true) => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = cerezleriYonet
    });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try { File.Delete(_veritabaniYolu); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* geçici dosya, önemsiz */ }
    }
}
