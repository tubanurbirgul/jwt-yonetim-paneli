using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using YonetimPaneli.Ayarlar;
using YonetimPaneli.Data;
using YonetimPaneli.Models;

namespace YonetimPaneli.Services;

public sealed class KimlikServisi : IKimlikServisi
{
    // Kullanıcı bulunamadığında da aynı maliyetli hash doğrulaması yapılır;
    // böylece cevap süresinden "bu e-posta kayıtlı mı" bilgisi sızmaz (timing attack).
    private static readonly Lazy<string> SahteHash = new(() =>
        new PasswordHasher<Kullanici>().HashPassword(new Kullanici(), Guid.NewGuid().ToString()));

    private readonly AppDbContext _db;
    private readonly IPasswordHasher<Kullanici> _hasher;
    private readonly ITokenServisi _token;
    private readonly IOturumDogrulayici _oturumDogrulayici;
    private readonly JwtAyarlari _jwt;
    private readonly GuvenlikAyarlari _guvenlik;
    private readonly TimeProvider _zaman;
    private readonly ILogger<KimlikServisi> _log;

    public KimlikServisi(
        AppDbContext db,
        IPasswordHasher<Kullanici> hasher,
        ITokenServisi token,
        IOturumDogrulayici oturumDogrulayici,
        IOptions<JwtAyarlari> jwt,
        IOptions<GuvenlikAyarlari> guvenlik,
        TimeProvider zaman,
        ILogger<KimlikServisi> log)
    {
        _db = db;
        _hasher = hasher;
        _token = token;
        _oturumDogrulayici = oturumDogrulayici;
        _jwt = jwt.Value;
        _guvenlik = guvenlik.Value;
        _zaman = zaman;
        _log = log;
    }

    private DateTime Simdi => _zaman.GetUtcNow().UtcDateTime;

    public static string EpostaNormallestir(string email) => email.Trim().ToLowerInvariant();

    public async Task<GirisSonucu> GirisYapAsync(string email, string sifre, IstemciBilgisi istemci, CancellationToken ct = default)
    {
        var normal = EpostaNormallestir(email);
        var kullanici = await _db.Kullanicilar.FirstOrDefaultAsync(k => k.Email == normal, ct);
        var simdi = Simdi;

        if (kullanici is null)
        {
            _hasher.VerifyHashedPassword(new Kullanici(), SahteHash.Value, sifre);
            _log.LogWarning("Başarısız giriş: kayıtlı olmayan e-posta. IP={Ip}", istemci.Ip);
            return GirisSonucu.Hatali;
        }

        if (kullanici.KilitBitisTarihiUtc > simdi)
        {
            _log.LogWarning("Kilitli hesaba giriş denemesi. KullaniciId={KullaniciId} IP={Ip}", kullanici.Id, istemci.Ip);
            return GirisSonucu.Kilitli(kullanici.KilitBitisTarihiUtc);
        }

        var dogrulama = _hasher.VerifyHashedPassword(kullanici, kullanici.SifreHash, sifre);
        if (dogrulama == PasswordVerificationResult.Failed)
        {
            kullanici.BasarisizGirisSayisi++;
            if (kullanici.BasarisizGirisSayisi >= _guvenlik.MaksimumBasarisizGiris)
            {
                kullanici.BasarisizGirisSayisi = 0;
                kullanici.KilitBitisTarihiUtc = simdi.AddMinutes(_guvenlik.KilitSuresiDakika);
                await _db.SaveChangesAsync(ct);
                _log.LogWarning("Hesap kilitlendi. KullaniciId={KullaniciId} IP={Ip} Bitis={Bitis}",
                    kullanici.Id, istemci.Ip, kullanici.KilitBitisTarihiUtc);
                return GirisSonucu.Kilitli(kullanici.KilitBitisTarihiUtc);
            }

            await _db.SaveChangesAsync(ct);
            _log.LogWarning("Başarısız giriş: hatalı şifre. KullaniciId={KullaniciId} IP={Ip} Deneme={Deneme}",
                kullanici.Id, istemci.Ip, kullanici.BasarisizGirisSayisi);
            return GirisSonucu.Hatali;
        }

        // Hash algoritması/iterasyon sayısı güncellendiyse şifreyi yeni ayarlarla tekrar hash'le
        if (dogrulama == PasswordVerificationResult.SuccessRehashNeeded)
            kullanici.SifreHash = _hasher.HashPassword(kullanici, sifre);

        kullanici.BasarisizGirisSayisi = 0;
        kullanici.KilitBitisTarihiUtc = null;

        var tokenler = YeniTokenCiftiEkle(kullanici, Guid.NewGuid(), istemci, simdi, _token.YenilemeTokeniUret());
        await _db.SaveChangesAsync(ct);

        _log.LogInformation("Başarılı giriş. KullaniciId={KullaniciId} IP={Ip}", kullanici.Id, istemci.Ip);
        return GirisSonucu.Basarili(tokenler);
    }

    public async Task<TokenCifti?> TokenYenileAsync(string yenilemeTokeni, IstemciBilgisi istemci, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(yenilemeTokeni)) return null;

        var hash = _token.Hashle(yenilemeTokeni);
        var kayit = await _db.YenilemeTokenleri
            .AsNoTracking()
            .Include(t => t.Kullanici)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (kayit?.Kullanici is null) return null;

        var simdi = Simdi;

        if (kayit.IptalTarihiUtc is not null)
        {
            // Döndürülmüş bir token tekrar geldi. Tolerans süresi dışındaysa bu, token'ın
            // çalındığına işarettir: saldırgan da meşru kullanıcı da artık devam edemesin.
            var gecenSure = simdi - kayit.IptalTarihiUtc.Value;
            if (kayit.IptalNedeni == IptalNedenleri.Yenilendi &&
                gecenSure > TimeSpan.FromSeconds(_guvenlik.YenilemeToleransiSaniye))
            {
                _log.LogWarning(
                    "Yenileme token'ı tekrar kullanıldı! Oturum ailesi iptal ediliyor. KullaniciId={KullaniciId} AileId={AileId} IP={Ip}",
                    kayit.KullaniciId, kayit.AileId, istemci.Ip);
                await AileyiIptalEtAsync(kayit.AileId, IptalNedenleri.TekrarKullanim, simdi, ct);
            }
            return null;
        }

        if (kayit.BitisTarihiUtc <= simdi) return null;
        if (kayit.Kullanici.KilitBitisTarihiUtc > simdi) return null;

        var yeniHam = _token.YenilemeTokeniUret();
        var yeniHash = _token.Hashle(yeniHam);

        await using var islem = await _db.Database.BeginTransactionAsync(ct);

        // Koşullu güncelleme: aynı token ile gelen eş zamanlı iki istekten yalnızca biri kazanır.
        var etkilenen = await _db.YenilemeTokenleri
            .Where(t => t.Id == kayit.Id && t.IptalTarihiUtc == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.IptalTarihiUtc, (DateTime?)simdi)
                .SetProperty(t => t.IptalNedeni, IptalNedenleri.Yenilendi)
                .SetProperty(t => t.YerineGelenTokenHash, yeniHash), ct);

        if (etkilenen == 0) return null;

        var tokenler = YeniTokenCiftiEkle(kayit.Kullanici, kayit.AileId, istemci, simdi, yeniHam);
        await _db.SaveChangesAsync(ct);
        await islem.CommitAsync(ct);

        return tokenler;
    }

    public async Task CikisYapAsync(string? yenilemeTokeni, CancellationToken ct = default)
    {
        var aileId = await AileIdBulAsync(yenilemeTokeni, ct);
        if (aileId is not null)
            await AileyiIptalEtAsync(aileId.Value, IptalNedenleri.CikisYapildi, Simdi, ct);
    }

    public async Task<IReadOnlyList<YenilemeTokeni>> AktifOturumlarAsync(int kullaniciId, CancellationToken ct = default)
    {
        var simdi = Simdi;
        return await _db.YenilemeTokenleri
            .AsNoTracking()
            .Where(t => t.KullaniciId == kullaniciId && t.IptalTarihiUtc == null && t.BitisTarihiUtc > simdi)
            .OrderByDescending(t => t.OlusturmaTarihiUtc)
            .ToListAsync(ct);
    }

    public async Task<Guid?> AileIdBulAsync(string? yenilemeTokeni, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(yenilemeTokeni)) return null;

        var hash = _token.Hashle(yenilemeTokeni);
        return await _db.YenilemeTokenleri
            .Where(t => t.TokenHash == hash)
            .Select(t => (Guid?)t.AileId)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> OturumuKapatAsync(int kullaniciId, Guid aileId, CancellationToken ct = default)
    {
        var simdi = Simdi;
        var etkilenen = await _db.YenilemeTokenleri
            .Where(t => t.KullaniciId == kullaniciId && t.AileId == aileId && t.IptalTarihiUtc == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.IptalTarihiUtc, (DateTime?)simdi)
                .SetProperty(t => t.IptalNedeni, IptalNedenleri.KullaniciKapatti), ct);
        return etkilenen > 0;
    }

    public async Task TumOturumlariKapatAsync(int kullaniciId, string neden, CancellationToken ct = default)
    {
        var simdi = Simdi;
        await _db.YenilemeTokenleri
            .Where(t => t.KullaniciId == kullaniciId && t.IptalTarihiUtc == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.IptalTarihiUtc, (DateTime?)simdi)
                .SetProperty(t => t.IptalNedeni, neden), ct);

        // Damga değişince daha önce verilmiş erişim token'ları da anında geçersiz olur
        var kullanici = await _db.Kullanicilar.FindAsync([kullaniciId], ct);
        if (kullanici is not null)
        {
            kullanici.GuvenlikDamgasi = Kullanici.YeniDamga();
            await _db.SaveChangesAsync(ct);
        }

        _oturumDogrulayici.OnbellegiTemizle(kullaniciId);
        _log.LogInformation("Tüm oturumlar kapatıldı. KullaniciId={KullaniciId} Neden={Neden}", kullaniciId, neden);
    }

    private Task AileyiIptalEtAsync(Guid aileId, string neden, DateTime simdi, CancellationToken ct) =>
        _db.YenilemeTokenleri
            .Where(t => t.AileId == aileId && t.IptalTarihiUtc == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.IptalTarihiUtc, (DateTime?)simdi)
                .SetProperty(t => t.IptalNedeni, neden), ct);

    private TokenCifti YeniTokenCiftiEkle(Kullanici kullanici, Guid aileId, IstemciBilgisi istemci, DateTime simdi, string hamYenilemeTokeni)
    {
        var erisim = _token.ErisimTokeniUret(kullanici);
        var yenilemeBitis = simdi.AddDays(_jwt.YenilemeTokenSuresiGun);

        _db.YenilemeTokenleri.Add(new YenilemeTokeni
        {
            KullaniciId = kullanici.Id,
            TokenHash = _token.Hashle(hamYenilemeTokeni),
            AileId = aileId,
            OlusturmaTarihiUtc = simdi,
            BitisTarihiUtc = yenilemeBitis,
            OlusturanIp = Kisalt(istemci.Ip, 45),
            CihazBilgisi = Kisalt(istemci.CihazBilgisi, 200)
        });

        return new TokenCifti(erisim.Deger, erisim.BitisUtc, hamYenilemeTokeni, yenilemeBitis);
    }

    private static string? Kisalt(string? deger, int uzunluk) =>
        string.IsNullOrEmpty(deger) ? null : deger.Length <= uzunluk ? deger : deger[..uzunluk];
}
