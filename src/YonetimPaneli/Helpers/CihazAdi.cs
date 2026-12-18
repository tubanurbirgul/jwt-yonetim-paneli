namespace YonetimPaneli.Helpers;

/// <summary>User-Agent'tan okunabilir kısa bir cihaz adı çıkarır ("Chrome · Windows").</summary>
public static class CihazAdi
{
    public static string Coz(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return "Bilinmeyen cihaz";

        var tarayici =
            Iceriyor(userAgent, "Edg/") ? "Edge" :
            Iceriyor(userAgent, "OPR/") ? "Opera" :
            Iceriyor(userAgent, "Firefox/") ? "Firefox" :
            Iceriyor(userAgent, "Chrome/") ? "Chrome" :
            Iceriyor(userAgent, "Safari/") ? "Safari" :
            Iceriyor(userAgent, "curl/") ? "curl" :
            "Diğer istemci";

        var sistem =
            Iceriyor(userAgent, "Windows") ? "Windows" :
            Iceriyor(userAgent, "Android") ? "Android" :
            Iceriyor(userAgent, "iPhone") || Iceriyor(userAgent, "iPad") ? "iOS" :
            Iceriyor(userAgent, "Mac OS") ? "macOS" :
            Iceriyor(userAgent, "Linux") ? "Linux" :
            null;

        return sistem is null ? tarayici : $"{tarayici} · {sistem}";
    }

    /// <summary>Cihaz türüne uygun Bootstrap ikonu.</summary>
    public static string Ikon(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return "bi-question-circle";
        if (Iceriyor(userAgent, "iPhone") || (Iceriyor(userAgent, "Android") && Iceriyor(userAgent, "Mobile"))) return "bi-phone";
        if (Iceriyor(userAgent, "iPad") || Iceriyor(userAgent, "Android")) return "bi-tablet";
        if (Iceriyor(userAgent, "curl/") || !Iceriyor(userAgent, "Mozilla/")) return "bi-terminal";
        return "bi-laptop";
    }

    private static bool Iceriyor(string metin, string aranan) =>
        metin.Contains(aranan, StringComparison.OrdinalIgnoreCase);
}
