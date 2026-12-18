using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YonetimPaneli.Altyapi;
using YonetimPaneli.Helpers;
using YonetimPaneli.Models;
using YonetimPaneli.Models.ViewModels;
using YonetimPaneli.Services;

namespace YonetimPaneli.Controllers;

public class HesapController(IKimlikServisi kimlik) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Giris(string? donusUrl)
    {
        // Zaten giriş yapılmışsa doğrudan panele gönder
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["DonusUrl"] = donusUrl;
        return View(new GirisViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(HizPolitikalari.Giris)]
    public async Task<IActionResult> Giris(GirisViewModel model, string? donusUrl, CancellationToken ct)
    {
        ViewData["DonusUrl"] = donusUrl;
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await kimlik.GirisYapAsync(model.Email, model.Sifre, IstemciBilgisi.Olustur(HttpContext), ct);

        switch (sonuc.Durum)
        {
            case GirisDurumu.HesapKilitli:
                ModelState.AddModelError(string.Empty,
                    "Çok fazla hatalı deneme yapıldı. Hesap geçici olarak kilitlendi" +
                    (sonuc.KilitBitisUtc is { } bitis ? $" ({ParaFormat.TarihUtc(bitis)} saatine kadar)." : "."));
                return View(model);

            case GirisDurumu.HataliBilgi:
                // Hangisinin yanlış olduğunu söylemiyoruz (kullanıcı adı tahminini zorlaştırır)
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
                return View(model);
        }

        KimlikCerezleri.Yaz(HttpContext, sonuc.Tokenler!);

        // Açık yönlendirme (open redirect) saldırısına karşı yalnızca site içi adreslere dön
        if (!string.IsNullOrEmpty(donusUrl) && Url.IsLocalUrl(donusUrl))
            return LocalRedirect(donusUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis(CancellationToken ct)
    {
        await kimlik.CikisYapAsync(Request.Cookies[KimlikCerezleri.Yenileme], ct);
        KimlikCerezleri.Temizle(HttpContext);
        return RedirectToAction(nameof(Giris));
    }

    [HttpGet]
    public IActionResult YetkisizErisim() => View();

    // Kullanıcının açık oturumları (her biri ayrı bir cihaz/tarayıcı girişidir)
    [HttpGet]
    public async Task<IActionResult> Oturumlarim(CancellationToken ct)
    {
        var model = new OturumlarViewModel
        {
            Oturumlar = await kimlik.AktifOturumlarAsync(User.KullaniciId()!.Value, ct),
            MevcutAileId = await kimlik.AileIdBulAsync(Request.Cookies[KimlikCerezleri.Yenileme], ct)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OturumuKapat(Guid aileId, CancellationToken ct)
    {
        var kapatildi = await kimlik.OturumuKapatAsync(User.KullaniciId()!.Value, aileId, ct);
        TempData[kapatildi ? "Basari" : "Hata"] = kapatildi ? "Oturum kapatıldı." : "Oturum bulunamadı.";
        return RedirectToAction(nameof(Oturumlarim));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TumOturumlariKapat(CancellationToken ct)
    {
        await kimlik.TumOturumlariKapatAsync(User.KullaniciId()!.Value, IptalNedenleri.TumOturumlarKapatildi, ct);
        KimlikCerezleri.Temizle(HttpContext);
        return RedirectToAction(nameof(Giris));
    }
}
