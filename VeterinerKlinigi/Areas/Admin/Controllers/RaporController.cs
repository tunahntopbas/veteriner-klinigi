using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// Rapor sayfası.
///
/// Bu action veritabanına gitmez, sadece boş sayfayı döner.
/// Veriler sayfa açıldıktan sonra jQuery ile REST API'den alınır:
///   GET /api/raporlar/hizmet-ozeti?baslangic=...&bitis=...
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RaporController : Controller
{
    // GET /Admin/Rapor
    public IActionResult Index()
    {
        ViewData["Title"] = "Hizmet Raporu";
        return View();
    }
}
