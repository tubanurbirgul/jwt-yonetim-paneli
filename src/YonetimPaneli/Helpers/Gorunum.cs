namespace YonetimPaneli.Helpers;

/// <summary>View'larda tekrar eden küçük sunum kuralları.</summary>
public static class Gorunum
{
    public const int KritikStokSiniri = 5;

    /// <summary>"Ayşe Yılmaz" → "AY"</summary>
    public static string BasHarfler(string? adSoyad)
    {
        if (string.IsNullOrWhiteSpace(adSoyad)) return "?";
        var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var harfler = parcalar.Length == 1
            ? parcalar[0][..1]
            : string.Concat(parcalar[0][..1], parcalar[^1][..1]);
        return harfler.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
    }

    /// <summary>Kullanıcıya göre sabit kalan avatar rengi.</summary>
    public static string AvatarRengi(int id) => $"renk-{Math.Abs(id) % 4 + 1}";

    public static string StokEtiketSinifi(int stok) =>
        stok == 0 ? "ton-kirmizi" : stok < KritikStokSiniri ? "ton-turuncu" : "ton-yesil";

    public static string StokMetni(int stok) =>
        stok == 0 ? "Tükendi" : stok < KritikStokSiniri ? "Kritik" : "Stokta";

    public static string StokDolguSinifi(int stok) =>
        stok == 0 ? "dolgu-kirmizi" : stok < KritikStokSiniri ? "dolgu-turuncu" : "dolgu-yesil";

    /// <summary>Stok çubuğu genişliği: 50 adet ve üzeri dolu kabul edilir, 10'luk adımlarla.</summary>
    public static string StokYuzdeSinifi(int stok)
    {
        var yuzde = Math.Clamp(stok * 2, 0, 100);
        if (stok > 0 && yuzde < 10) yuzde = 10;
        return $"yuzde-{yuzde / 10 * 10}";
    }

    public static string KategoriIkonu(string? ad) => (ad ?? string.Empty).ToLowerInvariant() switch
    {
        var a when a.Contains("elektronik") => "bi-cpu",
        var a when a.Contains("kırtasiye") || a.Contains("kirtasiye") => "bi-pencil",
        var a when a.Contains("mobilya") => "bi-lamp",
        var a when a.Contains("gıda") || a.Contains("gida") => "bi-basket",
        var a when a.Contains("giyim") => "bi-bag",
        _ => "bi-box-seam"
    };
}
