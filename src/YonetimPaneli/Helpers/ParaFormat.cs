using System.Globalization;

namespace YonetimPaneli.Helpers;

public static class ParaFormat
{
    private static readonly CultureInfo Turkce = new("tr-TR");
    private static readonly TimeZoneInfo Istanbul = IstanbulSaatDilimi();

    // 1250.5 -> "1.250,50 ₺"
    public static string TL(decimal tutar) => tutar.ToString("N2", Turkce) + " ₺";

    public static string Tarih(DateTime tarih) => tarih.ToString("dd.MM.yyyy HH:mm", Turkce);

    /// <summary>UTC saklanan tarihleri Türkiye saatine çevirerek gösterir.</summary>
    public static string TarihUtc(DateTime utc) =>
        Tarih(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Istanbul));

    /// <summary>Sunucu UTC'de çalışsa bile (ör. Docker) Türkiye saati.</summary>
    public static DateTime YerelSaat() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Istanbul);

    private static TimeZoneInfo IstanbulSaatDilimi()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
    }
}
