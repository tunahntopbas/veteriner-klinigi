using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>
/// REST API: randevular.
/// POST ile veritabanına yeni randevu yazılır. Başarılıysa 201 ve Location başlığı,
/// çakışma varsa nedeniyle birlikte 400 döner. MVC sayfası ve MCP aracı da aynı
/// RandevuServisi.OlusturAsync metodunu kullanır.
/// Bu uç çerezle kimlik doğruladığı için POST isteği [ValidateAntiForgeryToken] ile korunur.
/// İstek, sayfadaki token'ı "RequestVerificationToken" başlığında göndermelidir,
/// token yoksa 400 döner.
/// </summary>
[ApiController]
[Route("api/randevular")]
[Authorize]
[Produces("application/json")]
public class RandevularApiController : ControllerBase
{
    private readonly IRandevuServisi _randevular;

    public RandevularApiController(IRandevuServisi randevular)
    {
        _randevular = randevular;
    }

    // GET /api/randevular
    /// <summary>Giriş yapan kullanıcının görebildiği randevular.</summary>
    [HttpGet]
    [ProducesResponseType<List<RandevuDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<RandevuDto>>> Listele()
    {
        var liste = await _randevular.ListeleAsync(User.Bilgi());
        return Ok(liste.Select(r => r.ToDto()).ToList());
    }

    // GET /api/randevular/7
    /// <summary>Tek randevu.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<HataDto>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _randevular.GetirAsync(id, User.Bilgi());
        if (randevu is null)
            return NotFound(new HataDto("Randevu bulunamadı."));
        return Ok(randevu.ToDto());
    }

    // POST /api/randevular
    // Gövde: { "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-01T10:30:00" }
    /// <summary>Yeni randevu oluşturur ("Bekliyor"). Uygun değilse 400 ve nedenini döner.</summary>
    // Bu uç tarayıcının oturum çerezini kullandığı için başka bir site, giriş yapmış kullanıcının
    // tarayıcısından istek göndermeye çalışabilir. Bu yüzden MVC formlarındaki gibi token istenir.
    // Token "RequestVerificationToken" başlığıyla gönderilir, değeri sayfadaki formun
    // gizli __RequestVerificationToken alanından alınır. Token yoksa ya da yanlışsa 400 döner.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<HataDto>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<HataDto>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto girdi)
    {
        // [ApiController] sayesinde girdi geçersizse buraya gelinmez, otomatik olarak 400 döner.
        var kb = User.Bilgi();
        var sonuc = await _randevular.OlusturAsync(
            new RandevuTalebi(girdi.EvcilHayvanId, girdi.HizmetId, girdi.VeterinerId, girdi.Baslangic, girdi.SahipNotu), kb);

        if (sonuc.Bulunamadi)
            return NotFound(new HataDto(sonuc.Hata!));       // hayvan yoksa ya da başkasınınsa 404
        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Hata!));     // örneğin "Hekim 10:00-10:30 arası başka randevuda" ise 400

        var olusan = await _randevular.GetirAsync(sonuc.Veri!.Id, kb);

        // 201 Created döner, Location başlığında yeni randevunun adresi (/api/randevular/{id}) olur.
        return CreatedAtAction(nameof(Getir), new { id = olusan!.Id }, olusan.ToDto());
    }
}
