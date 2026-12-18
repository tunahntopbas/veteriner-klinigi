using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Üyenin (hayvan sahibinin) randevu işlemleri.
/// Üye hayvanını, hizmeti ve uygun hekimi seçerek randevu alır. Saat uygun değilse
/// servisten gelen hata formda gösterilir. Bekleyen randevu düzenlenebilir ya da iptal edilebilir.
/// Başkasının randevusunun id'si yazılırsa 404 döner.
/// REST API (POST /api/randevular) ve MCP aracı (randevu_olustur) da aynı servis metodunu kullanır.
/// </summary>
[Authorize(Roles = Roller.Uye)]
public class RandevuController : Controller
{
    private readonly IRandevuServisi _randevular;
    private readonly IEvcilHayvanServisi _hayvanlar;
    private readonly IHizmetServisi _hizmetler;

    public RandevuController(IRandevuServisi randevular, IEvcilHayvanServisi hayvanlar, IHizmetServisi hizmetler)
    {
        _randevular = randevular;
        _hayvanlar = hayvanlar;
        _hizmetler = hizmetler;
    }

    // GET /Randevu?sayfa=2
    public async Task<IActionResult> Index(int sayfa = 1)
    {
        ViewData["Title"] = "Randevularım";
        return View(await _randevular.SayfaliListeleAsync(User.Bilgi(), null, sayfa));
    }

    // GET /Randevu/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevular.GetirAsync(id, User.Bilgi());
        if (randevu is null)
            return NotFound();
        ViewData["Title"] = $"Randevu #{id}";
        return View(randevu);
    }

    // GET /Randevu/Olustur?hayvanId=1
    [HttpGet]
    // Ana sayfadaki hızlı randevu kartından gelinirse hizmet, gün, hekim ve saat önceden seçili gelir:
    // /Randevu/Olustur?hizmetId=1&tarih=2026-12-07&veterinerId=1&saat=10:00  (son kontrol yine POST'ta serviste yapılır)
    public async Task<IActionResult> Olustur(int? hayvanId, int? hizmetId, DateOnly? tarih, int? veterinerId, TimeOnly? saat)
    {
        ViewData["Title"] = "Randevu Al";
        var vm = new RandevuFormVM { EvcilHayvanId = hayvanId ?? 0, HizmetId = hizmetId ?? 0, VeterinerId = veterinerId ?? 0, Saat = saat };
        if (tarih is not null) vm.Tarih = tarih.Value;
        await SecenekleriDoldurAsync(vm);

        if (vm.Hayvanlar.Count == 0)
        {
            TempData["Hata"] = "Randevu almak için önce bir evcil hayvan ekleyin.";
            return RedirectToAction("Ekle", "EvcilHayvan");
        }
        return View("Form", vm);
    }

    // POST /Randevu/Olustur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(RandevuFormVM girdi)
    {
        ViewData["Title"] = "Randevu Al";
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(girdi);
            return View("Form", girdi);
        }

        // Sayfadaki boş saat listesi sadece kolaylık için. Gizli alanlar elle değiştirilebilir,
        // bu yüzden müsaitlik ve çakışma kontrolü serviste tekrar yapılır.
        var sonuc = await _randevular.OlusturAsync(TalepOlustur(girdi), User.Bilgi());
        if (!sonuc.Basarili)
        {
            // Saat uygun değilse nedeni formun üstünde gösterilir.
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            await SecenekleriDoldurAsync(girdi);
            return View("Form", girdi);
        }

        TempData["Mesaj"] = "Randevu talebiniz alındı. Durum: Bekliyor — klinik onaylayınca kesinleşecek.";
        return RedirectToAction(nameof(Detay), new { id = sonuc.Veri!.Id });
    }

    // GET /Randevu/Duzenle/5  (sadece "Bekliyor" durumundaki randevular)
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var r = await _randevular.GetirAsync(id, User.Bilgi());
        if (r is null)
            return NotFound();
        if (r.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece onay bekleyen randevular değiştirilebilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        if (r.BaslangicZamani <= DateTime.Now)
        {
            TempData["Hata"] = "Saati geçmiş randevu değiştirilemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        ViewData["Title"] = $"Randevu #{id} — Değiştir";
        var vm = new RandevuFormVM
        {
            Id = r.Id, EvcilHayvanId = r.EvcilHayvanId, HizmetId = r.HizmetId, VeterinerId = r.VeterinerId,
            Tarih = DateOnly.FromDateTime(r.BaslangicZamani), Saat = TimeOnly.FromDateTime(r.BaslangicZamani),
            SahipNotu = r.SahipNotu
        };
        await SecenekleriDoldurAsync(vm);
        return View("Form", vm);
    }

    // POST /Randevu/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuFormVM girdi)
    {
        ViewData["Title"] = $"Randevu #{id} — Değiştir";
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(girdi);
            return View("Form", girdi);
        }

        var sonuc = await _randevular.GuncelleAsync(id, TalepOlustur(girdi), User.Bilgi());
        if (sonuc.Bulunamadi)
            return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            await SecenekleriDoldurAsync(girdi);
            return View("Form", girdi);
        }

        TempData["Mesaj"] = "Randevu güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // POST /Randevu/Iptal/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevular.IptalEtAsync(id, User.Bilgi());
        if (sonuc.Bulunamadi)
            return NotFound();
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Randevu iptal edildi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    // ---------------------------------------------------------------

    private static RandevuTalebi TalepOlustur(RandevuFormVM vm) =>
        new(vm.EvcilHayvanId, vm.HizmetId, vm.VeterinerId, vm.Tarih.ToDateTime(vm.Saat!.Value), vm.SahipNotu);

    // Açılır listeler için kullanıcının kendi hayvanları ve aktif hizmetler.
    private async Task SecenekleriDoldurAsync(RandevuFormVM vm)
    {
        vm.Hayvanlar = await _hayvanlar.ListeleAsync(User.Bilgi());
        vm.HizmetListesi = await _hizmetler.ListeleAsync(sadeceAktifler: true);
    }
}
