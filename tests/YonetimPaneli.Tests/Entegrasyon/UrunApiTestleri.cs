using System.Net;
using System.Net.Http.Json;
using YonetimPaneli.Contracts;
using YonetimPaneli.Tests.Yardimcilar;
using static YonetimPaneli.Tests.Yardimcilar.TestUygulamaFabrikasi;

namespace YonetimPaneli.Tests.Entegrasyon;

public class UrunApiTestleri(TestUygulamaFabrikasi fabrika) : IClassFixture<TestUygulamaFabrikasi>
{
    private readonly HttpClient _istemci = fabrika.IstemciOlustur();

    private async Task<HttpResponseMessage> Gonder(HttpMethod metot, string url, string token, object? govde = null)
    {
        var istek = TestYardimcilari.BearerIstek(metot, url, token);
        if (govde is not null) istek.Content = JsonContent.Create(govde);
        return await _istemci.SendAsync(istek);
    }

    [Fact]
    public async Task Giris_yapmis_kullanici_urunleri_sayfali_listeler()
    {
        var token = (await _istemci.ApiGirisAsync(KullaniciEmail, KullaniciSifre)).ErisimTokeni;

        var yanit = await Gonder(HttpMethod.Get, "/api/urunler?sayfa=1&sayfaBoyutu=2", token);
        var sonuc = await yanit.Content.ReadFromJsonAsync<SayfaliSonuc<UrunDto>>();

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal(2, sonuc!.Ogeler.Count);
        Assert.True(sonuc.ToplamKayit >= 6);
        Assert.True(sonuc.ToplamSayfa >= 3);
    }

    [Fact]
    public async Task Arama_filtresi_uygulanir()
    {
        var token = (await _istemci.ApiGirisAsync(KullaniciEmail, KullaniciSifre)).ErisimTokeni;

        var yanit = await Gonder(HttpMethod.Get, "/api/urunler?arama=Klavye", token);
        var sonuc = await yanit.Content.ReadFromJsonAsync<SayfaliSonuc<UrunDto>>();

        Assert.Single(sonuc!.Ogeler);
        Assert.Equal("Mekanik Klavye", sonuc.Ogeler[0].Ad);
    }

    [Fact]
    public async Task Kullanici_rolu_urun_ekleyemez_403()
    {
        var token = (await _istemci.ApiGirisAsync(KullaniciEmail, KullaniciSifre)).ErisimTokeni;

        var yanit = await Gonder(HttpMethod.Post, "/api/urunler", token,
            new { ad = "Yetkisiz Ürün", fiyat = 10m, stok = 1, kategoriId = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, yanit.StatusCode);
    }

    [Fact]
    public async Task Admin_urun_ekler_gunceller_ve_siler()
    {
        var token = (await _istemci.ApiGirisAsync(AdminEmail, AdminSifre)).ErisimTokeni;

        var ekle = await Gonder(HttpMethod.Post, "/api/urunler", token,
            new { ad = "USB-C Hub", fiyat = 899.90m, stok = 12, kategoriId = 1 });
        Assert.Equal(HttpStatusCode.Created, ekle.StatusCode);
        Assert.NotNull(ekle.Headers.Location);
        var urun = (await ekle.Content.ReadFromJsonAsync<UrunDto>())!;
        Assert.Equal("Elektronik", urun.KategoriAdi);

        var guncelle = await Gonder(HttpMethod.Put, $"/api/urunler/{urun.Id}", token,
            new { ad = "USB-C Hub (7 port)", fiyat = 999m, stok = 10, kategoriId = 1 });
        Assert.Equal(HttpStatusCode.NoContent, guncelle.StatusCode);

        var getir = await Gonder(HttpMethod.Get, $"/api/urunler/{urun.Id}", token);
        Assert.Equal("USB-C Hub (7 port)", (await getir.Content.ReadFromJsonAsync<UrunDto>())!.Ad);

        var sil = await Gonder(HttpMethod.Delete, $"/api/urunler/{urun.Id}", token);
        Assert.Equal(HttpStatusCode.NoContent, sil.StatusCode);

        var tekrarGetir = await Gonder(HttpMethod.Get, $"/api/urunler/{urun.Id}", token);
        Assert.Equal(HttpStatusCode.NotFound, tekrarGetir.StatusCode);
    }

    [Fact]
    public async Task Olmayan_kategoriye_urun_eklenemez_400()
    {
        var token = (await _istemci.ApiGirisAsync(AdminEmail, AdminSifre)).ErisimTokeni;

        var yanit = await Gonder(HttpMethod.Post, "/api/urunler", token,
            new { ad = "Kategorisiz", fiyat = 5m, stok = 1, kategoriId = 9999 });

        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
    }

    [Fact]
    public async Task Gecersiz_fiyat_dogrulama_hatasi_doner()
    {
        var token = (await _istemci.ApiGirisAsync(AdminEmail, AdminSifre)).ErisimTokeni;

        var yanit = await Gonder(HttpMethod.Post, "/api/urunler", token,
            new { ad = "Negatif", fiyat = -1m, stok = 1, kategoriId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
    }
}
