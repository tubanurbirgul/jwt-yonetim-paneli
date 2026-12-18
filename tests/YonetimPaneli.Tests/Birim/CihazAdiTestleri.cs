using YonetimPaneli.Helpers;

namespace YonetimPaneli.Tests.Birim;

public class CihazAdiTestleri
{
    [Theory]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36", "Chrome · Windows")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36 Edg/131.0", "Edge · Windows")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1", "Safari · iOS")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64; rv:133.0) Gecko/20100101 Firefox/133.0", "Firefox · Linux")]
    [InlineData("curl/8.5.0", "curl")]
    [InlineData(null, "Bilinmeyen cihaz")]
    public void User_agent_okunabilir_cihaz_adina_cevrilir(string? userAgent, string beklenen)
    {
        Assert.Equal(beklenen, CihazAdi.Coz(userAgent));
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0 Safari/537.36", "bi-laptop")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) Safari/604.1", "bi-phone")]
    [InlineData("Mozilla/5.0 (Linux; Android 14; Pixel 8) Chrome/131.0 Mobile Safari/537.36", "bi-phone")]
    [InlineData("curl/8.5.0", "bi-terminal")]
    public void User_agent_uygun_ikona_cevrilir(string userAgent, string beklenen)
    {
        Assert.Equal(beklenen, CihazAdi.Ikon(userAgent));
    }
}
