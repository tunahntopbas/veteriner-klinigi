using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Kayıt, giriş ve çıkış işlemleri.
///
/// Identity'nin hazır sayfaları yerine kendi controller'ımızı yazdık. Hazır sayfalar
/// Razor Pages ile gelir ve İngilizcedir. Burada her adım açıkça görünüyor: UserManager
/// kullanıcıyı oluşturur, SignInManager parolayı kontrol edip giriş çerezini yazar.
/// </summary>
public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    // İkisi de Program.cs'teki AddIdentity ile kaydediliyor.
    public HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    // ---------------------------------------------------------------
    // KAYIT
    // ---------------------------------------------------------------

    // GET /Hesap/Kayit
    [HttpGet]
    public IActionResult Kayit()
    {
        ViewData["Title"] = "Üye Ol";
        return View(new KayitVM());
    }

    // POST /Hesap/Kayit
    // Yeni kullanıcı her zaman "Uye" rolüyle oluşur.
    // Rol formdan alınmaz, böylece kimse kendini admin yapamaz.
    [HttpPost]
    [ValidateAntiForgeryToken] // formdaki gizli token kontrol edilir (CSRF)
    public async Task<IActionResult> Kayit(KayitVM girdi)
    {
        ViewData["Title"] = "Üye Ol";

        // Sunucu tarafı doğrulama
        if (!ModelState.IsValid)
            return View(girdi);

        // Kullanıcı nesnesini kendimiz oluşturuyoruz, formdan fazladan alan gelemez.
        var kullanici = new Kullanici
        {
            UserName = girdi.Eposta,
            Email = girdi.Eposta,
            AdSoyad = girdi.AdSoyad,
            PhoneNumber = girdi.Telefon
        };

        // CreateAsync parolayı kurallara göre kontrol eder ve hash'leyerek kaydeder.
        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, girdi.Sifre);
        if (!sonuc.Succeeded)
        {
            // Identity'nin hatalarını (zayıf parola, kayıtlı e-posta gibi) forma ekle.
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, IdentityHatasiniCevir(hata));
            return View(girdi);
        }

        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);
        await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

        // Kayıttan sonra yönlendiriyoruz, sayfa yenilenince form tekrar gönderilmesin.
        TempData["Mesaj"] = $"Hoş geldiniz, {kullanici.AdSoyad}! Şimdi evcil hayvanınızı ekleyebilirsiniz.";
        return RedirectToAction("Index", "EvcilHayvan");
    }

    // ---------------------------------------------------------------
    // GİRİŞ
    // ---------------------------------------------------------------

    // GET /Hesap/Giris?DonusAdresi=/Randevu
    [HttpGet]
    public IActionResult Giris(string? donusAdresi)
    {
        // Zaten giriş yapmışsa formu tekrar gösterme.
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("AnaSayfa", "Home");

        ViewData["Title"] = "Giriş Yap";
        return View(new GirisVM { DonusAdresi = donusAdresi });
    }

    // POST /Hesap/Giris
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisVM girdi)
    {
        ViewData["Title"] = "Giriş Yap";
        if (!ModelState.IsValid)
            return View(girdi);

        // Parolayı kontrol eder, doğruysa giriş çerezini yazar.
        // lockoutOnFailure: art arda yanlış denemede hesap bir süre kilitlenir.
        var sonuc = await _girisYoneticisi.PasswordSignInAsync(
            girdi.Eposta, girdi.Sifre, girdi.BeniHatirla, lockoutOnFailure: true);

        if (sonuc.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme. Lütfen birkaç dakika sonra tekrar deneyin.");
            return View(girdi);
        }
        if (!sonuc.Succeeded)
        {
            // "E-posta yok" ile "parola yanlış" ayrı gösterilmez, saldırgana bilgi verilmesin.
            ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
            return View(girdi);
        }

        // Sadece kendi sitemizdeki adreslere geri dönülür (open redirect koruması).
        if (!string.IsNullOrEmpty(girdi.DonusAdresi) && Url.IsLocalUrl(girdi.DonusAdresi))
            return LocalRedirect(girdi.DonusAdresi);

        return await RoleGoreYonlendirAsync(girdi.Eposta);
    }

    // POST /Hesap/Cikis  (çıkış POST ile yapılır, bir link ya da resimle kimse çıkış yaptırılamasın)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        // Üst barda giriş bağlantısı olmadığı için çıkıştan sonra giriş sayfası açılır.
        return RedirectToAction(nameof(Giris));
    }

    // GET /Hesap/ErisimEngellendi  (giriş yapmış ama rolü yetmeyen kullanıcı buraya gelir, 403)
    public IActionResult ErisimEngellendi()
    {
        ViewData["Title"] = "Erişim Engellendi";
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    // ---------------------------------------------------------------
    // Yardımcılar
    // ---------------------------------------------------------------

    // Girişten sonra herkes ana sayfaya gider. Ana sayfa role göre üye, hekim ya da admin özeti gösterir.
    private Task<IActionResult> RoleGoreYonlendirAsync(string eposta) =>
        Task.FromResult<IActionResult>(RedirectToAction("AnaSayfa", "Home"));

    // Identity'nin hata kodlarını Türkçe mesaja çevirir.
    private static string IdentityHatasiniCevir(IdentityError hata) => hata.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresiyle zaten bir hesap var.",
        "PasswordTooShort" => "Parola en az 6 karakter olmalı.",
        "PasswordRequiresDigit" => "Parola en az bir rakam içermeli.",
        "PasswordRequiresUpper" => "Parola en az bir büyük harf içermeli.",
        "PasswordRequiresLower" => "Parola en az bir küçük harf içermeli.",
        "PasswordRequiresNonAlphanumeric" => "Parola en az bir sembol (! . * gibi) içermeli.",
        "InvalidEmail" => "Geçersiz e-posta adresi.",
        _ => hata.Description
    };
}
