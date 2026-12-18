using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using YonetimPaneli.Ayarlar;
using YonetimPaneli.Data;
using YonetimPaneli.Models;
using YonetimPaneli.Services;
using YonetimPaneli.Tests.Yardimcilar;

namespace YonetimPaneli.Tests.Birim;

/// <summary>
/// Kimlik servisinin iş kuralları: kilitleme, token rotasyonu, tekrar kullanım tespiti.
/// Gerçek bir (bellek içi) SQLite veritabanı ve ileri sarılabilen saat kullanılır.
/// </summary>
public sealed class KimlikServisiTestleri : IDisposable
{
    private const string Email = "test@panel.com";
    private const string Sifre = "Sifre123!";
    private static readonly IstemciBilgisi Istemci = new("127.0.0.1", "xunit");

    private readonly SqliteConnection _baglanti;
    private readonly AppDbContext _db;
    private readonly AyarlanabilirZaman _zaman = new(DateTimeOffset.UtcNow);
    private readonly TokenServisi _tokenServisi;
    private readonly KimlikServisi _servis;
    private readonly int _kullaniciId;

    public KimlikServisiTestleri()
    {
        _baglanti = new SqliteConnection("DataSource=:memory:");
        _baglanti.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_baglanti).Options);
        _db.Database.EnsureCreated();

        var hasher = new PasswordHasher<Kullanici>();
        var kullanici = new Kullanici { AdSoyad = "Test Kullanıcı", Email = Email, Rol = Roller.Kullanici };
        kullanici.SifreHash = hasher.HashPassword(kullanici, Sifre);
        _db.Kullanicilar.Add(kullanici);
        _db.SaveChanges();
        _kullaniciId = kullanici.Id;

        var jwt = Options.Create(new JwtAyarlari
        {
            Key = "kimlik-servisi-testleri-icin-uzun-bir-anahtar",
            Issuer = "test",
            Audience = "test",
            ErisimTokenSuresiDakika = 15,
            YenilemeTokenSuresiGun = 7
        });
        var guvenlik = Options.Create(new GuvenlikAyarlari
        {
            MaksimumBasarisizGiris = 3,
            KilitSuresiDakika = 15,
            YenilemeToleransiSaniye = 10
        });

        _tokenServisi = new TokenServisi(jwt, _zaman);
        var dogrulayici = new OturumDogrulayici(_db, new MemoryCache(new MemoryCacheOptions()));
        _servis = new KimlikServisi(_db, hasher, _tokenServisi, dogrulayici, jwt, guvenlik, _zaman,
            NullLogger<KimlikServisi>.Instance);
    }

    private async Task<TokenCifti> GirisYapAsync()
    {
        var sonuc = await _servis.GirisYapAsync(Email, Sifre, Istemci);
        Assert.Equal(GirisDurumu.Basarili, sonuc.Durum);
        return sonuc.Tokenler!;
    }

    private Task<YenilemeTokeni> KayitAsync(string hamToken)
    {
        var hash = _tokenServisi.Hashle(hamToken);
        return _db.YenilemeTokenleri.AsNoTracking().SingleAsync(t => t.TokenHash == hash);
    }

    [Fact]
    public async Task Dogru_bilgilerle_giris_token_cifti_uretir_ve_tokenin_sadece_hashini_saklar()
    {
        var tokenler = await GirisYapAsync();

        var kayit = await KayitAsync(tokenler.YenilemeTokeni);
        Assert.NotEqual(tokenler.YenilemeTokeni, kayit.TokenHash);
        Assert.Null(kayit.IptalTarihiUtc);
        Assert.Equal("127.0.0.1", kayit.OlusturanIp);
    }

    [Fact]
    public async Task Eposta_buyuk_kucuk_harf_ve_bosluklardan_etkilenmez()
    {
        var sonuc = await _servis.GirisYapAsync("  TEST@Panel.COM ", Sifre, Istemci);

        Assert.Equal(GirisDurumu.Basarili, sonuc.Durum);
    }

    [Fact]
    public async Task Kayitli_olmayan_eposta_hatali_bilgi_doner()
    {
        var sonuc = await _servis.GirisYapAsync("yok@panel.com", Sifre, Istemci);

        Assert.Equal(GirisDurumu.HataliBilgi, sonuc.Durum);
        Assert.Null(sonuc.Tokenler);
    }

    [Fact]
    public async Task Hatali_deneme_siniri_asilinca_hesap_kilitlenir_ve_sure_dolunca_acilir()
    {
        Assert.Equal(GirisDurumu.HataliBilgi, (await _servis.GirisYapAsync(Email, "yanlis", Istemci)).Durum);
        Assert.Equal(GirisDurumu.HataliBilgi, (await _servis.GirisYapAsync(Email, "yanlis", Istemci)).Durum);
        Assert.Equal(GirisDurumu.HesapKilitli, (await _servis.GirisYapAsync(Email, "yanlis", Istemci)).Durum);

        // Kilitliyken doğru şifre de kabul edilmez
        Assert.Equal(GirisDurumu.HesapKilitli, (await _servis.GirisYapAsync(Email, Sifre, Istemci)).Durum);

        _zaman.Ilerle(TimeSpan.FromMinutes(16));
        Assert.Equal(GirisDurumu.Basarili, (await _servis.GirisYapAsync(Email, Sifre, Istemci)).Durum);
    }

    [Fact]
    public async Task Basarili_giris_hatali_deneme_sayacini_sifirlar()
    {
        await _servis.GirisYapAsync(Email, "yanlis", Istemci);
        await _servis.GirisYapAsync(Email, "yanlis", Istemci);
        await GirisYapAsync();

        // Sayaç sıfırlandığı için tekrar iki hatalı deneme kilitlemez
        await _servis.GirisYapAsync(Email, "yanlis", Istemci);
        var sonuc = await _servis.GirisYapAsync(Email, "yanlis", Istemci);
        Assert.Equal(GirisDurumu.HataliBilgi, sonuc.Durum);
    }

    [Fact]
    public async Task Yenileme_tokeni_dondurulur_ve_eskisi_iptal_edilir()
    {
        var ilk = await GirisYapAsync();

        var ikinci = await _servis.TokenYenileAsync(ilk.YenilemeTokeni, Istemci);

        Assert.NotNull(ikinci);
        Assert.NotEqual(ilk.YenilemeTokeni, ikinci.YenilemeTokeni);

        var eski = await KayitAsync(ilk.YenilemeTokeni);
        var yeni = await KayitAsync(ikinci.YenilemeTokeni);
        Assert.Equal(IptalNedenleri.Yenilendi, eski.IptalNedeni);
        Assert.Equal(yeni.TokenHash, eski.YerineGelenTokenHash);
        Assert.Equal(eski.AileId, yeni.AileId);
        Assert.Null(yeni.IptalTarihiUtc);
    }

    [Fact]
    public async Task Kullanilmis_token_tolerans_disinda_tekrar_gelirse_tum_aile_iptal_edilir()
    {
        var ilk = await GirisYapAsync();
        var ikinci = await _servis.TokenYenileAsync(ilk.YenilemeTokeni, Istemci);
        Assert.NotNull(ikinci);

        _zaman.Ilerle(TimeSpan.FromSeconds(11));

        // Saldırgan çalınan eski token'ı kullanıyor
        Assert.Null(await _servis.TokenYenileAsync(ilk.YenilemeTokeni, Istemci));

        // Meşru kullanıcının güncel token'ı da artık geçersiz → yeniden giriş gerekir
        Assert.Null(await _servis.TokenYenileAsync(ikinci.YenilemeTokeni, Istemci));
        Assert.Equal(IptalNedenleri.TekrarKullanim, (await KayitAsync(ikinci.YenilemeTokeni)).IptalNedeni);
    }

    [Fact]
    public async Task Tolerans_icinde_gelen_eski_token_reddedilir_ama_aileyi_iptal_etmez()
    {
        var ilk = await GirisYapAsync();
        var ikinci = await _servis.TokenYenileAsync(ilk.YenilemeTokeni, Istemci);
        Assert.NotNull(ikinci);

        _zaman.Ilerle(TimeSpan.FromSeconds(2));

        // Eş zamanlı iki sekme aynı anda yenilemeye çalıştı gibi düşünün
        Assert.Null(await _servis.TokenYenileAsync(ilk.YenilemeTokeni, Istemci));
        Assert.NotNull(await _servis.TokenYenileAsync(ikinci.YenilemeTokeni, Istemci));
    }

    [Fact]
    public async Task Suresi_dolmus_yenileme_tokeni_reddedilir()
    {
        var tokenler = await GirisYapAsync();

        _zaman.Ilerle(TimeSpan.FromDays(8));

        Assert.Null(await _servis.TokenYenileAsync(tokenler.YenilemeTokeni, Istemci));
    }

    [Fact]
    public async Task Bilinmeyen_yenileme_tokeni_reddedilir()
    {
        Assert.Null(await _servis.TokenYenileAsync(_tokenServisi.YenilemeTokeniUret(), Istemci));
        Assert.Null(await _servis.TokenYenileAsync("", Istemci));
    }

    [Fact]
    public async Task Cikis_yapinca_yenileme_tokeni_kullanilamaz()
    {
        var tokenler = await GirisYapAsync();

        await _servis.CikisYapAsync(tokenler.YenilemeTokeni);

        Assert.Null(await _servis.TokenYenileAsync(tokenler.YenilemeTokeni, Istemci));
        Assert.Equal(IptalNedenleri.CikisYapildi, (await KayitAsync(tokenler.YenilemeTokeni)).IptalNedeni);
    }

    [Fact]
    public async Task Tek_oturumu_kapatmak_diger_cihazlari_etkilemez()
    {
        var laptop = await GirisYapAsync();
        var telefon = await GirisYapAsync();
        var laptopAilesi = (await KayitAsync(laptop.YenilemeTokeni)).AileId;

        Assert.True(await _servis.OturumuKapatAsync(_kullaniciId, laptopAilesi));

        Assert.Null(await _servis.TokenYenileAsync(laptop.YenilemeTokeni, Istemci));
        Assert.NotNull(await _servis.TokenYenileAsync(telefon.YenilemeTokeni, Istemci));
    }

    [Fact]
    public async Task Baska_kullanicinin_oturumu_kapatilamaz()
    {
        var tokenler = await GirisYapAsync();
        var aile = (await KayitAsync(tokenler.YenilemeTokeni)).AileId;

        Assert.False(await _servis.OturumuKapatAsync(_kullaniciId + 999, aile));
        Assert.NotNull(await _servis.TokenYenileAsync(tokenler.YenilemeTokeni, Istemci));
    }

    [Fact]
    public async Task Tum_oturumlari_kapatmak_tokenleri_iptal_eder_ve_guvenlik_damgasini_degistirir()
    {
        await GirisYapAsync();
        await GirisYapAsync();
        var eskiDamga = await Damga();
        Assert.Equal(2, (await _servis.AktifOturumlarAsync(_kullaniciId)).Count);

        await _servis.TumOturumlariKapatAsync(_kullaniciId, IptalNedenleri.TumOturumlarKapatildi);

        Assert.Empty(await _servis.AktifOturumlarAsync(_kullaniciId));
        Assert.NotEqual(eskiDamga, await Damga());
    }

    private Task<string> Damga() => _db.Kullanicilar.AsNoTracking()
        .Where(k => k.Id == _kullaniciId).Select(k => k.GuvenlikDamgasi).SingleAsync();

    public void Dispose()
    {
        _db.Dispose();
        _baglanti.Dispose();
    }
}
