using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using YonetimPaneli.Contracts;

namespace YonetimPaneli.Tests.Yardimcilar;

public static partial class TestYardimcilari
{
    public static async Task<TokenYaniti> ApiGirisAsync(this HttpClient istemci, string email, string sifre)
    {
        var yanit = await istemci.PostAsJsonAsync("/api/auth/giris", new { email, sifre });
        yanit.EnsureSuccessStatusCode();
        return (await yanit.Content.ReadFromJsonAsync<TokenYaniti>())!;
    }

    public static HttpRequestMessage BearerIstek(HttpMethod metot, string url, string token)
    {
        var istek = new HttpRequestMessage(metot, url);
        istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return istek;
    }

    /// <summary>Formdaki gizli anti-forgery alanının değerini HTML'den okur.</summary>
    public static string AntiforgeryTokeni(string html)
    {
        var eslesme = AntiforgeryRegex().Match(html);
        Assert.True(eslesme.Success, "Sayfada __RequestVerificationToken bulunamadı.");
        return eslesme.Groups[1].Value;
    }

    /// <summary>Set-Cookie başlıklarını ad → değer sözlüğüne çevirir.</summary>
    public static Dictionary<string, string> CerezleriOku(HttpResponseMessage yanit)
    {
        var sonuc = new Dictionary<string, string>();
        if (!yanit.Headers.TryGetValues("Set-Cookie", out var basliklar)) return sonuc;

        foreach (var baslik in basliklar)
        {
            var ilkKisim = baslik.Split(';')[0];
            var esittir = ilkKisim.IndexOf('=');
            if (esittir > 0) sonuc[ilkKisim[..esittir]] = ilkKisim[(esittir + 1)..];
        }
        return sonuc;
    }

    [GeneratedRegex("__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryRegex();
}
