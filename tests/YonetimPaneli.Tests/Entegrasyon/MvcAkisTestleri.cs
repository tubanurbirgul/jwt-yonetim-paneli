using System.Net;
using YonetimPaneli.Tests.Yardimcilar;
using static YonetimPaneli.Tests.Yardimcilar.TestUygulamaFabrikasi;

namespace YonetimPaneli.Tests.Entegrasyon;

/// <summary>Tarayıcı akışı: çerezde JWT, anti-forgery, rol yönlendirmeleri, sessiz yenileme.</summary>
public class MvcAkisTestleri(TestUygulamaFabrikasi fabrika) : IClassFixture<TestUygulamaFabrikasi>
{
    private static async Task<HttpResponseMessage> FormlaGirisAsync(HttpClient istemci, string email, string sifre, string? donusUrl = null)
    {
        var html = await istemci.GetStringAsync("/Hesap/Giris");
        var url = donusUrl is null ? "/Hesap/Giris" : "/Hesap/Giris?donusUrl=" + Uri.EscapeDataString(donusUrl);

        return await istemci.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Sifre"] = sifre,
            ["__RequestVerificationToken"] = TestYardimcilari.AntiforgeryTokeni(html)
        }));
    }

    [Fact]
    public async Task Giris_yapmamis_kullanici_donus_adresiyle_giris_sayfasina_yonlendirilir()
    {
        var yanit = await fabrika.IstemciOlustur().GetAsync("/Urun");

        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.Equal("/Hesap/Giris?donusUrl=%2FUrun", yanit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Basarili_giris_httponly_cerezleri_yazar_ve_panele_yonlendirir()
    {
        var istemci = fabrika.IstemciOlustur();

        var yanit = await FormlaGirisAsync(istemci, AdminEmail, AdminSifre);

        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.Equal("/", yanit.Headers.Location?.OriginalString);

        var setCookie = string.Join("\n", yanit.Headers.GetValues("Set-Cookie"));
        Assert.Contains("jwt=", setCookie);
        Assert.Contains("yenileme=", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);

        var panel = await istemci.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, panel.StatusCode);
        Assert.Contains("Stok Değeri", await panel.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Giristen_sonra_donus_adresine_gidilir()
    {
        var yanit = await FormlaGirisAsync(fabrika.IstemciOlustur(), AdminEmail, AdminSifre, "/Kategori");

        Assert.Equal("/Kategori", yanit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Dis_adrese_donus_engellenir_open_redirect()
    {
        var yanit = await FormlaGirisAsync(fabrika.IstemciOlustur(), AdminEmail, AdminSifre, "https://kotu-site.example");

        Assert.Equal("/", yanit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Hatali_sifrede_genel_hata_mesaji_gosterilir()
    {
        var yanit = await FormlaGirisAsync(fabrika.IstemciOlustur(), AdminEmail, "yanlis");

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Contains("E-posta veya şifre hatalı.", await yanit.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Antiforgery_tokeni_olmayan_giris_reddedilir()
    {
        var yanit = await fabrika.IstemciOlustur().PostAsync("/Hesap/Giris", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["Email"] = AdminEmail, ["Sifre"] = AdminSifre }));

        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
    }

    [Fact]
    public async Task Kullanici_rolu_admin_sayfasina_giremez()
    {
        var istemci = fabrika.IstemciOlustur();
        await FormlaGirisAsync(istemci, KullaniciEmail, KullaniciSifre);

        var yanit = await istemci.GetAsync("/Kullanici");

        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.Equal("/Hesap/YetkisizErisim", yanit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Admin_kullanicilar_sayfasini_gorur()
    {
        var istemci = fabrika.IstemciOlustur();
        await FormlaGirisAsync(istemci, AdminEmail, AdminSifre);

        var yanit = await istemci.GetAsync("/Kullanici");

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Urun")]
    [InlineData("/Urun?sirala=fiyat_desc")]
    [InlineData("/Urun?stok=kritik&sirala=stok")]
    [InlineData("/Urun?arama=Klavye&kategoriId=1&sayfa=99")]
    [InlineData("/Urun/Ekle")]
    [InlineData("/Urun/Duzenle/1")]
    [InlineData("/Kategori")]
    [InlineData("/Kategori/Ekle")]
    [InlineData("/Kullanici")]
    [InlineData("/Kullanici/Ekle")]
    [InlineData("/Hesap/Oturumlarim")]
    public async Task Admin_sayfalari_hatasiz_acilir(string url)
    {
        var istemci = fabrika.IstemciOlustur();
        await FormlaGirisAsync(istemci, AdminEmail, AdminSifre);

        var yanit = await istemci.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
    }

    [Fact]
    public async Task Urun_listesi_sayfalanir_ve_siralanir()
    {
        var istemci = fabrika.IstemciOlustur();
        await FormlaGirisAsync(istemci, AdminEmail, AdminSifre);

        var html = await istemci.GetStringAsync("/Urun?sirala=fiyat_desc");

        // En pahalı ürün (27" Monitör), en ucuz üründen (Tükenmez Kalem) önce gelmeli
        Assert.True(html.IndexOf("Monitör", StringComparison.Ordinal) < html.IndexOf("Tükenmez Kalem", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Olmayan_sayfa_404_durum_sayfasi_gosterir()
    {
        var istemci = fabrika.IstemciOlustur();
        await FormlaGirisAsync(istemci, AdminEmail, AdminSifre);

        var yanit = await istemci.GetAsync("/Urun/Duzenle/999999");

        Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
        Assert.Contains("Sayfa bulunamadı", await yanit.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Erisim_cerezi_yoksa_yenileme_cereziyle_sessizce_yeni_token_alinir()
    {
        // Çerezleri elle yönetiyoruz: erişim çerezinin süresi dolmuş gibi sadece yenileme çerezini gönderiyoruz
        var istemci = fabrika.IstemciOlustur(cerezleriYonet: false);

        var girisSayfasi = await istemci.GetAsync("/Hesap/Giris");
        var antiforgeryCerezleri = TestYardimcilari.CerezleriOku(girisSayfasi);
        var token = TestYardimcilari.AntiforgeryTokeni(await girisSayfasi.Content.ReadAsStringAsync());

        var girisIstegi = new HttpRequestMessage(HttpMethod.Post, "/Hesap/Giris")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = AdminEmail,
                ["Sifre"] = AdminSifre,
                ["__RequestVerificationToken"] = token
            })
        };
        girisIstegi.Headers.Add("Cookie", string.Join("; ", antiforgeryCerezleri.Select(c => $"{c.Key}={c.Value}")));
        var girisCerezleri = TestYardimcilari.CerezleriOku(await istemci.SendAsync(girisIstegi));
        var yenileme = girisCerezleri["yenileme"];

        var panelIstegi = new HttpRequestMessage(HttpMethod.Get, "/");
        panelIstegi.Headers.Add("Cookie", $"yenileme={yenileme}");
        var panel = await istemci.SendAsync(panelIstegi);

        Assert.Equal(HttpStatusCode.OK, panel.StatusCode);
        var yeniCerezler = TestYardimcilari.CerezleriOku(panel);
        Assert.True(yeniCerezler.ContainsKey("jwt"));
        Assert.NotEqual(yenileme, yeniCerezler["yenileme"]); // rotasyon
    }

    [Fact]
    public async Task Cikis_cerezleri_temizler()
    {
        var istemci = fabrika.IstemciOlustur();
        await FormlaGirisAsync(istemci, KullaniciEmail, KullaniciSifre);
        var panelHtml = await istemci.GetStringAsync("/");

        var cikis = await istemci.PostAsync("/Hesap/Cikis", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = TestYardimcilari.AntiforgeryTokeni(panelHtml)
        }));
        Assert.Equal(HttpStatusCode.Redirect, cikis.StatusCode);

        var sonra = await istemci.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, sonra.StatusCode);
    }
}
