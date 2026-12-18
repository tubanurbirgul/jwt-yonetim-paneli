using System.Net;
using System.Net.Http.Json;
using YonetimPaneli.Contracts;
using YonetimPaneli.Tests.Yardimcilar;
using static YonetimPaneli.Tests.Yardimcilar.TestUygulamaFabrikasi;

namespace YonetimPaneli.Tests.Entegrasyon;

public class ApiKimlikDogrulamaTestleri(TestUygulamaFabrikasi fabrika) : IClassFixture<TestUygulamaFabrikasi>
{
    private readonly HttpClient _istemci = fabrika.IstemciOlustur();

    [Fact]
    public async Task Dogru_bilgilerle_giris_erisim_ve_yenileme_tokeni_doner()
    {
        var tokenler = await _istemci.ApiGirisAsync(AdminEmail, AdminSifre);

        Assert.False(string.IsNullOrWhiteSpace(tokenler.ErisimTokeni));
        Assert.False(string.IsNullOrWhiteSpace(tokenler.YenilemeTokeni));
        Assert.Equal("Bearer", tokenler.TokenTuru);
        Assert.True(tokenler.ErisimTokeniBitis < tokenler.YenilemeTokeniBitis);
    }

    [Fact]
    public async Task Hatali_sifre_401_problem_details_doner()
    {
        var yanit = await _istemci.PostAsJsonAsync("/api/auth/giris", new { email = AdminEmail, sifre = "yanlis-sifre" });

        Assert.Equal(HttpStatusCode.Unauthorized, yanit.StatusCode);
        Assert.Equal("application/problem+json", yanit.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Gecersiz_istek_govdesi_400_doner()
    {
        var yanit = await _istemci.PostAsJsonAsync("/api/auth/giris", new { email = "eposta-degil", sifre = "" });

        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
    }

    [Fact]
    public async Task Token_olmadan_korumali_uc_401_doner()
    {
        var yanit = await _istemci.GetAsync("/api/urunler");

        Assert.Equal(HttpStatusCode.Unauthorized, yanit.StatusCode);
    }

    [Fact]
    public async Task Bozulmus_token_401_doner()
    {
        var tokenler = await _istemci.ApiGirisAsync(KullaniciEmail, KullaniciSifre);
        var bozuk = tokenler.ErisimTokeni[..^4] + "AAAA";

        var yanit = await _istemci.SendAsync(TestYardimcilari.BearerIstek(HttpMethod.Get, "/api/urunler", bozuk));

        Assert.Equal(HttpStatusCode.Unauthorized, yanit.StatusCode);
    }

    [Fact]
    public async Task Api_cerezdeki_tokeni_kabul_etmez()
    {
        var tokenler = await _istemci.ApiGirisAsync(KullaniciEmail, KullaniciSifre);
        var istek = new HttpRequestMessage(HttpMethod.Get, "/api/urunler");
        istek.Headers.Add("Cookie", $"jwt={tokenler.ErisimTokeni}");

        var yanit = await fabrika.IstemciOlustur(cerezleriYonet: false).SendAsync(istek);

        Assert.Equal(HttpStatusCode.Unauthorized, yanit.StatusCode);
    }

    [Fact]
    public async Task Ben_ucu_tokendaki_kullaniciyi_doner()
    {
        var tokenler = await _istemci.ApiGirisAsync(AdminEmail, AdminSifre);

        var yanit = await _istemci.SendAsync(TestYardimcilari.BearerIstek(HttpMethod.Get, "/api/auth/ben", tokenler.ErisimTokeni));
        var ben = await yanit.Content.ReadFromJsonAsync<KullaniciBilgisi>();

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal(AdminEmail, ben!.Email);
        Assert.Equal("Admin", ben.Rol);
    }

    [Fact]
    public async Task Yenileme_rotasyonu_ve_tekrar_kullanim_tespiti_calisir()
    {
        var ilk = await _istemci.ApiGirisAsync(AdminEmail, AdminSifre);

        var yanit1 = await _istemci.PostAsJsonAsync("/api/auth/yenile", new { yenilemeTokeni = ilk.YenilemeTokeni });
        Assert.Equal(HttpStatusCode.OK, yanit1.StatusCode);
        var ikinci = (await yanit1.Content.ReadFromJsonAsync<TokenYaniti>())!;

        // Aynı (artık kullanılmış) token ikinci kez → reddedilir ve aile iptal edilir
        var yanit2 = await _istemci.PostAsJsonAsync("/api/auth/yenile", new { yenilemeTokeni = ilk.YenilemeTokeni });
        Assert.Equal(HttpStatusCode.Unauthorized, yanit2.StatusCode);

        var yanit3 = await _istemci.PostAsJsonAsync("/api/auth/yenile", new { yenilemeTokeni = ikinci.YenilemeTokeni });
        Assert.Equal(HttpStatusCode.Unauthorized, yanit3.StatusCode);
    }

    [Fact]
    public async Task Cikistan_sonra_yenileme_tokeni_gecersizdir()
    {
        var tokenler = await _istemci.ApiGirisAsync(KullaniciEmail, KullaniciSifre);

        var cikis = await _istemci.PostAsJsonAsync("/api/auth/cikis", new { yenilemeTokeni = tokenler.YenilemeTokeni });
        var yenile = await _istemci.PostAsJsonAsync("/api/auth/yenile", new { yenilemeTokeni = tokenler.YenilemeTokeni });

        Assert.Equal(HttpStatusCode.NoContent, cikis.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, yenile.StatusCode);
    }

    [Fact]
    public async Task Tum_oturumlar_kapatilinca_suresi_dolmamis_erisim_tokeni_de_reddedilir()
    {
        // Ayrı fabrika: diğer testlerin kullandığı hesapların damgası değişmesin
        using var ayriFabrika = new TestUygulamaFabrikasi();
        var istemci = ayriFabrika.IstemciOlustur();
        var tokenler = await istemci.ApiGirisAsync(KullaniciEmail, KullaniciSifre);

        var once = await istemci.SendAsync(TestYardimcilari.BearerIstek(HttpMethod.Get, "/api/auth/ben", tokenler.ErisimTokeni));
        Assert.Equal(HttpStatusCode.OK, once.StatusCode);

        var kapat = await istemci.SendAsync(TestYardimcilari.BearerIstek(HttpMethod.Post, "/api/auth/tum-oturumlari-kapat", tokenler.ErisimTokeni));
        Assert.Equal(HttpStatusCode.NoContent, kapat.StatusCode);

        // İmzası ve süresi hâlâ geçerli ama güvenlik damgası değişti
        var sonra = await istemci.SendAsync(TestYardimcilari.BearerIstek(HttpMethod.Get, "/api/auth/ben", tokenler.ErisimTokeni));
        Assert.Equal(HttpStatusCode.Unauthorized, sonra.StatusCode);
    }

    [Fact]
    public async Task Ust_uste_hatali_sifre_hesabi_kilitler()
    {
        using var ayriFabrika = new TestUygulamaFabrikasi();
        var istemci = ayriFabrika.IstemciOlustur();

        HttpResponseMessage? son = null;
        for (var i = 0; i < 5; i++)
            son = await istemci.PostAsJsonAsync("/api/auth/giris", new { email = KullaniciEmail, sifre = "yanlis" });

        Assert.Equal(HttpStatusCode.Locked, son!.StatusCode);

        var dogruSifre = await istemci.PostAsJsonAsync("/api/auth/giris", new { email = KullaniciEmail, sifre = KullaniciSifre });
        Assert.Equal(HttpStatusCode.Locked, dogruSifre.StatusCode);
    }

    [Fact]
    public async Task Hiz_siniri_asilinca_429_doner()
    {
        using var ayriFabrika = new TestUygulamaFabrikasi { GirisSiniri = 3 };
        var istemci = ayriFabrika.IstemciOlustur();

        for (var i = 0; i < 3; i++)
        {
            var yanit = await istemci.PostAsJsonAsync("/api/auth/giris", new { email = AdminEmail, sifre = "yanlis" });
            Assert.Equal(HttpStatusCode.Unauthorized, yanit.StatusCode);
        }

        var engellenen = await istemci.PostAsJsonAsync("/api/auth/giris", new { email = AdminEmail, sifre = AdminSifre });
        Assert.Equal(HttpStatusCode.TooManyRequests, engellenen.StatusCode);
        Assert.True(engellenen.Headers.Contains("Retry-After"));
    }
}
