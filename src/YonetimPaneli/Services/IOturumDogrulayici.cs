namespace YonetimPaneli.Services;

/// <summary>
/// Erişim token'ındaki güvenlik damgasını veritabanındakiyle karşılaştırır.
/// JWT'ler normalde süresi dolana kadar geçerlidir; bu kontrol sayesinde
/// "tüm oturumları kapat" veya kullanıcı silme işlemleri anında etkili olur.
/// </summary>
public interface IOturumDogrulayici
{
    Task<bool> GecerliMiAsync(int kullaniciId, string guvenlikDamgasi, CancellationToken ct = default);
    void OnbellegiTemizle(int kullaniciId);
}
