using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using YonetimPaneli.Altyapi;
using YonetimPaneli.Ayarlar;
using YonetimPaneli.Models;

namespace YonetimPaneli.Services;

public sealed class TokenServisi : ITokenServisi
{
    private readonly JwtAyarlari _ayar;
    private readonly TimeProvider _zaman;
    private readonly SigningCredentials _imza;
    private readonly JsonWebTokenHandler _isleyici = new();

    public TokenServisi(IOptions<JwtAyarlari> ayarlar, TimeProvider zaman)
    {
        _ayar = ayarlar.Value;
        _zaman = zaman;
        _imza = new SigningCredentials(ImzaAnahtari(_ayar.Key), SecurityAlgorithms.HmacSha256);
    }

    public static SymmetricSecurityKey ImzaAnahtari(string anahtar) => new(Encoding.UTF8.GetBytes(anahtar));

    public ErisimTokeni ErisimTokeniUret(Kullanici kullanici)
    {
        var simdi = _zaman.GetUtcNow().UtcDateTime;
        var bitis = simdi.AddMinutes(_ayar.ErisimTokenSuresiDakika);

        var tanim = new SecurityTokenDescriptor
        {
            Issuer = _ayar.Issuer,
            Audience = _ayar.Audience,
            IssuedAt = simdi,
            NotBefore = simdi,
            Expires = bitis,
            SigningCredentials = _imza,
            Claims = new Dictionary<string, object>
            {
                [Talepler.Id] = kullanici.Id.ToString(),
                [Talepler.Ad] = kullanici.AdSoyad,
                [Talepler.Eposta] = kullanici.Email,
                [Talepler.Rol] = kullanici.Rol,
                [Talepler.GuvenlikDamgasi] = kullanici.GuvenlikDamgasi,
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()
            }
        };

        return new ErisimTokeni(_isleyici.CreateToken(tanim), bitis);
    }

    public string YenilemeTokeniUret() =>
        Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));

    public string Hashle(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
