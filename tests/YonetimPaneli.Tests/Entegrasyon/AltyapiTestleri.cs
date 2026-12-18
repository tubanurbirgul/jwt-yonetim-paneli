using System.Net;
using YonetimPaneli.Tests.Yardimcilar;

namespace YonetimPaneli.Tests.Entegrasyon;

public class AltyapiTestleri(TestUygulamaFabrikasi fabrika) : IClassFixture<TestUygulamaFabrikasi>
{
    [Fact]
    public async Task Guvenlik_basliklari_eklenir()
    {
        var yanit = await fabrika.IstemciOlustur().GetAsync("/Hesap/Giris");

        Assert.Equal("nosniff", yanit.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", yanit.Headers.GetValues("X-Frame-Options").Single());
        var csp = yanit.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.DoesNotContain("unsafe-inline", csp);
        Assert.Contains("script-src 'self';", csp); // harici CDN yok, tüm kütüphaneler yerel
        Assert.False(yanit.Headers.Contains("Server"));
    }

    [Theory]
    [InlineData("/lib/bootstrap/css/bootstrap.min.css")]
    [InlineData("/lib/chartjs/chart.umd.min.js")]
    [InlineData("/css/site.css")]
    [InlineData("/js/site.js")]
    public async Task Statik_dosyalar_giris_yapmadan_sunulur(string yol)
    {
        var yanit = await fabrika.IstemciOlustur().GetAsync(yol);

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
    }

    [Fact]
    public async Task Saglik_ucu_anonim_erisilebilir_ve_saglikli_doner()
    {
        var yanit = await fabrika.IstemciOlustur().GetAsync("/saglik");

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal("Healthy", await yanit.Content.ReadAsStringAsync());
    }
}
