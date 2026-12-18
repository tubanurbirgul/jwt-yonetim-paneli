namespace YonetimPaneli.Tests.Yardimcilar;

/// <summary>Testlerde zamanı ileri sarmak için (kilit süresi, token süresi, tolerans).</summary>
public sealed class AyarlanabilirZaman(DateTimeOffset baslangic) : TimeProvider
{
    private DateTimeOffset _simdi = baslangic;

    public override DateTimeOffset GetUtcNow() => _simdi;

    public void Ilerle(TimeSpan sure) => _simdi += sure;
}
