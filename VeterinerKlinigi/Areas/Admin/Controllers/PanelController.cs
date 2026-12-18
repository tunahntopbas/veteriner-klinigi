using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// Admin panelinin ana sayfası: özet sayılar ve kısayollar.
/// [Area("Admin")] olduğu için adresler /Admin/... ile başlar, görünümler Areas/Admin/Views altında aranır.
/// [Authorize(Roles = Admin)] sınıfın üstünde, bu yüzden içindeki bütün action'lar korunur.
/// Admin olmayan biri girerse 403 sayfası açılır.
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
    // Sayılar ve 7 günlük grafik ana sayfadaki admin özetiyle aynı yerden gelir (OzetServisi ve _AdminOzeti),
    // böylece iki sayfada farklı sayılar görünmez.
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
