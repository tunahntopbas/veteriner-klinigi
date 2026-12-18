using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>
/// REST API: hekimler.
/// LINQ ile filtreleme yapılır: tüm hekimleri listeleme ve belirli bir tarihte
/// seçilen hizmet için uygun hekimleri bulma. Entity yerine DTO döner (200, 400, 404).
/// Randevu alma sayfası (Views/Randevu/Form.cshtml) hizmet ve tarih seçilince
/// GET /api/veterinerler/uygun ucunu jQuery ile çağırır ve hekimleri boş saatleriyle gösterir.
/// [ApiController] model doğrulamasını kendisi yapar, geçersiz girdide 400 döner.
/// MVC controller'dan farkı sayfa (View) değil JSON döndürmesidir, bu yüzden ControllerBase yeterli.
/// </summary>
[ApiController]
[Route("api/veterinerler")]
[Produces("application/json")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly IVeterinerServisi _veterinerler;
    private readonly IMusaitlikServisi _musaitlik;
    private readonly IHizmetServisi _hizmetler;

    public VeterinerlerApiController(IVeterinerServisi veterinerler, IMusaitlikServisi musaitlik, IHizmetServisi hizmetler)
    {
        _veterinerler = veterinerler;
        _musaitlik = musaitlik;
        _hizmetler = hizmetler;
    }

    // GET /api/veterinerler
    // GET /api/veterinerler?uzmanlik=cerrahi
    // Tüm hekimleri listeler, istenirse uzmanlığa göre LINQ ile filtreler.
    /// <summary>Aktif hekimleri listeler. İsteğe bağlı: uzmanlık adına göre filtre.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<List<VeterinerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] string? uzmanlik)
    {
        var hekimler = await _veterinerler.ListeleAsync(sadeceAktifler: true);

        var sonuc = hekimler
            .Where(v => string.IsNullOrWhiteSpace(uzmanlik)
                        || v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik, StringComparison.OrdinalIgnoreCase)))
            .Select(v => v.ToDto())
            .ToList();

        return Ok(sonuc);                                   // 200
    }

    // GET /api/veterinerler/3
    /// <summary>Tek bir hekimin bilgileri.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<VeterinerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<HataDto>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var hekim = await _veterinerler.GetirAsync(id);
        if (hekim is null || !hekim.Aktif)
            return NotFound(new HataDto("Hekim bulunamadı."));   // 404
        return Ok(hekim.ToDto());                                 // 200
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-01
    // Belirli bir tarihte seçilen hizmet için uygun hekimler.
    /// <summary>Seçilen gün ve hizmet için uygun hekimler ve boş başlangıç saatleri.</summary>
    [HttpGet("uygun")]
    [AllowAnonymous]
    [ProducesResponseType<List<UygunHekimDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<HataDto>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<HataDto>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<UygunHekimDto>>> Uygun([FromQuery] int hizmetId, [FromQuery] DateOnly tarih)
    {
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new HataDto("Geçmiş bir tarih için uygunluk sorgulanamaz."));   // 400
        if (tarih > DateOnly.FromDateTime(DateTime.Today.AddDays(MusaitlikServisi.EnFazlaGunSonra)))
            return BadRequest(new HataDto($"Randevu en fazla {MusaitlikServisi.EnFazlaGunSonra} gün sonrasına alınabilir."));

        var hizmet = await _hizmetler.GetirAsync(hizmetId);
        if (hizmet is null || !hizmet.Aktif)
            return NotFound(new HataDto("Hizmet bulunamadı."));                               // 404

        var uygunlar = await _musaitlik.UygunHekimleriGetirAsync(hizmetId, tarih);
        return Ok(uygunlar.Select(u => u.ToDto()).ToList());                                 // 200 (liste boş da olabilir)
    }
}
