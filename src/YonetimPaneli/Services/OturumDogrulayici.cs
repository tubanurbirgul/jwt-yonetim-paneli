using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using YonetimPaneli.Data;

namespace YonetimPaneli.Services;

public sealed class OturumDogrulayici(AppDbContext db, IMemoryCache onbellek) : IOturumDogrulayici
{
    // Her istekte veritabanına gitmemek için damga kısa süre önbellekte tutulur.
    private static readonly TimeSpan OnbellekSuresi = TimeSpan.FromSeconds(30);

    public async Task<bool> GecerliMiAsync(int kullaniciId, string guvenlikDamgasi, CancellationToken ct = default)
    {
        var anahtar = Anahtar(kullaniciId);
        if (!onbellek.TryGetValue(anahtar, out string? guncelDamga))
        {
            guncelDamga = await db.Kullanicilar
                .AsNoTracking()
                .Where(k => k.Id == kullaniciId)
                .Select(k => k.GuvenlikDamgasi)
                .FirstOrDefaultAsync(ct);

            onbellek.Set(anahtar, guncelDamga, OnbellekSuresi);
        }

        // Kullanıcı silinmişse guncelDamga null olur → token geçersiz
        return guncelDamga is not null &&
               string.Equals(guncelDamga, guvenlikDamgasi, StringComparison.Ordinal);
    }

    public void OnbellegiTemizle(int kullaniciId) => onbellek.Remove(Anahtar(kullaniciId));

    private static string Anahtar(int kullaniciId) => $"guvenlik-damgasi:{kullaniciId}";
}
