using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Evcil hayvan işlemleri: listeleme, detay, ekleme, düzenleme ve silme.
/// Bir üye birden fazla hayvan kaydedebilir (tür, ırk, doğum tarihi, kilo).
/// Başkasının hayvanının id'si yazılırsa servis null döner ve 404 gösterilir
/// (kontrol Services/YetkiSorgulari.cs içinde).
/// Giriş yapmayan kullanıcı giriş sayfasına gönderilir.
/// Hayvanı sadece üye ekler. Üye kendi hayvanını, hekim hastasını, admin hepsini görür.
/// </summary>
[Authorize]
public class EvcilHayvanController : Controller
{
    private readonly IEvcilHayvanServisi _hayvanlar;

    public EvcilHayvanController(IEvcilHayvanServisi hayvanlar)
    {
        _hayvanlar = hayvanlar;
    }

    // GET /EvcilHayvan
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = User.IsInRole(Roller.Uye) ? "Hayvanlarım" : "Evcil Hayvanlar";
        return View(await _hayvanlar.ListeleAsync(User.Bilgi()));
    }

    // GET /EvcilHayvan/Detay/1  (aşılar sayfada jQuery ile API'den yüklenir)
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _hayvanlar.GetirAsync(id, User.Bilgi());
        if (hayvan is null)
            return NotFound();          // hayvan yoksa da başkasınınsa da 404
        ViewData["Title"] = hayvan.Ad;
        return View(hayvan);
    }

    // GET /EvcilHayvan/Ekle
    [HttpGet]
    [Authorize(Roles = Roller.Uye)]
    public IActionResult Ekle()
    {
        ViewData["Title"] = "Yeni Hayvan";
        return View("Form", new EvcilHayvanVM());
    }

    // POST /EvcilHayvan/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Ekle(EvcilHayvanVM girdi)
    {
        ViewData["Title"] = "Yeni Hayvan";
        if (!ModelState.IsValid)
            return View("Form", girdi);

        var sonuc = await _hayvanlar.EkleAsync(VmdenEntity(girdi), User.Bilgi());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View("Form", girdi);
        }

        TempData["Mesaj"] = $"{girdi.Ad} kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = sonuc.Veri!.Id });
    }

    // GET /EvcilHayvan/Duzenle/1
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var h = await _hayvanlar.GetirAsync(id, User.Bilgi());
        if (h is null || !DuzenleyebilirMi(h))
            return NotFound();

        ViewData["Title"] = $"{h.Ad} — Düzenle";
        return View("Form", new EvcilHayvanVM
        {
            Id = h.Id, Ad = h.Ad, Tur = h.Tur, Irk = h.Irk, DogumTarihi = h.DogumTarihi, Kilo = h.Kilo
        });
    }

    // POST /EvcilHayvan/Duzenle/1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanVM girdi)
    {
        ViewData["Title"] = "Düzenle";
        if (!ModelState.IsValid)
            return View("Form", girdi);

        var sonuc = await _hayvanlar.GuncelleAsync(id, VmdenEntity(girdi), User.Bilgi());
        if (sonuc.Bulunamadi)
            return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View("Form", girdi);
        }

        TempData["Mesaj"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // GET /EvcilHayvan/Sil/1  (onay sayfası)
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var h = await _hayvanlar.GetirAsync(id, User.Bilgi());
        if (h is null || !DuzenleyebilirMi(h))
            return NotFound();
        ViewData["Title"] = $"{h.Ad} — Sil";
        return View(h);
    }

    // POST /EvcilHayvan/Sil/1
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var sonuc = await _hayvanlar.SilAsync(id, User.Bilgi());
        if (sonuc.Bulunamadi)
            return NotFound();
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Detay), new { id });
        }
        TempData["Mesaj"] = "Hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Veteriner hayvanı görebilir ama sahibin bilgilerini değiştiremez.
    private bool DuzenleyebilirMi(EvcilHayvan h) => User.IsInRole(Roller.Admin) || h.SahipId == User.Bilgi().Id;

    private static EvcilHayvan VmdenEntity(EvcilHayvanVM vm) => new()
    {
        Ad = vm.Ad.Trim(), Tur = vm.Tur, Irk = vm.Irk, DogumTarihi = vm.DogumTarihi, Kilo = vm.Kilo
    };
}
