using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using YonetimPaneli.Ayarlar;
using YonetimPaneli.Models;
using YonetimPaneli.Services;

namespace YonetimPaneli.Tests.Birim;

public class TokenServisiTestleri
{
    private static readonly JwtAyarlari Ayar = new()
    {
        Key = "birim-testi-icin-en-az-otuz-iki-karakterlik-anahtar",
        Issuer = "test-issuer",
        Audience = "test-audience",
        ErisimTokenSuresiDakika = 15
    };

    private readonly TokenServisi _servis = new(Options.Create(Ayar), TimeProvider.System);

    private static readonly Kullanici OrnekKullanici = new()
    {
        Id = 42,
        AdSoyad = "Ayşe Yılmaz",
        Email = "ayse@panel.com",
        Rol = Roller.Admin,
        GuvenlikDamgasi = "damga-123"
    };

    private static TokenValidationParameters Parametreler(string anahtar) => new()
    {
        ValidIssuer = Ayar.Issuer,
        ValidAudience = Ayar.Audience,
        IssuerSigningKey = TokenServisi.ImzaAnahtari(anahtar),
        ClockSkew = TimeSpan.Zero
    };

    [Fact]
    public async Task Erisim_tokeni_gecerli_imza_ve_dogru_taleplerle_uretilir()
    {
        var token = _servis.ErisimTokeniUret(OrnekKullanici);

        var sonuc = await new JsonWebTokenHandler().ValidateTokenAsync(token.Deger, Parametreler(Ayar.Key));

        Assert.True(sonuc.IsValid, sonuc.Exception?.Message);
        Assert.Equal("42", sonuc.Claims["sub"].ToString());
        Assert.Equal("Ayşe Yılmaz", sonuc.Claims["name"].ToString());
        Assert.Equal("Admin", sonuc.Claims["role"].ToString());
        Assert.Equal("damga-123", sonuc.Claims["sstamp"].ToString());
        Assert.True(sonuc.Claims.ContainsKey("jti"));
    }

    [Fact]
    public void Erisim_tokeninin_suresi_ayardaki_kadardir()
    {
        var once = DateTime.UtcNow;
        var token = _servis.ErisimTokeniUret(OrnekKullanici);

        Assert.InRange(token.BitisUtc, once.AddMinutes(15).AddSeconds(-5), once.AddMinutes(15).AddSeconds(5));
    }

    [Fact]
    public async Task Baska_anahtarla_dogrulanan_token_reddedilir()
    {
        var token = _servis.ErisimTokeniUret(OrnekKullanici);

        var sonuc = await new JsonWebTokenHandler().ValidateTokenAsync(
            token.Deger, Parametreler("tamamen-baska-bir-anahtar-otuz-iki-karakterden-uzun"));

        Assert.False(sonuc.IsValid);
    }

    [Fact]
    public void Yenileme_tokenleri_benzersiz_ve_yeterince_uzundur()
    {
        var tokenler = Enumerable.Range(0, 200).Select(_ => _servis.YenilemeTokeniUret()).ToList();

        Assert.Equal(tokenler.Count, tokenler.Distinct().Count());
        Assert.All(tokenler, t => Assert.True(t.Length >= 86, "64 bayt → en az 86 base64url karakter"));
    }

    [Fact]
    public void Hash_deterministik_ve_64_karakter_hex_olur()
    {
        var token = _servis.YenilemeTokeniUret();

        var hash1 = _servis.Hashle(token);
        var hash2 = _servis.Hashle(token);

        Assert.Equal(hash1, hash2);
        Assert.Matches(new Regex("^[0-9a-f]{64}$"), hash1);
        Assert.NotEqual(token, hash1);
    }
}
