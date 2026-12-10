using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// ÖDEV Beklenen-AdminPaneli — Admin panelinin ana sayfası (özet sayılar + kısayollar).
///
/// [Area("Admin")] → adresler /Admin/... ile başlar ve görünümler Areas/Admin/Views altında aranır.
/// [Authorize(Roles = Admin)] → Admin olmayan biri girerse 403 (ErisimEngellendi sayfası).
/// Bu attribute sınıfın üstünde olduğu için İÇİNDEKİ TÜM action'lar korunur.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController : Controller
{
    private readonly IOzetServisi _ozet;

    public PanelController(IOzetServisi ozet)
    {
        _ozet = ozet;
    }

    // GET /Admin  veya  /Admin/Panel
    // 25.11: sayılar ve 7 günlük grafik ana sayfadaki admin özetiyle AYNI (OzetServisi + _AdminOzeti partial'ı);
    // iki yerde ayrı hesaplanıp birbirini tutmayan sayılar olmasın. Controller veritabanına doğrudan gitmez.
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Yönetim Paneli";
        var model = new AnaSayfaVM
        {
            Selam = "Yönetim paneli",
            KlinikDurumu = "",
            KlinikAcik = false,
            Admin = await _ozet.AdminOzetiAsync()
        };
        return View(model);
    }
}
