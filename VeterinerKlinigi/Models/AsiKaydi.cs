using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Bir hayvana yapılan aşı: aşı adı, yapıldığı tarih ve sonraki doz tarihi.
/// Yaklaşan aşılar, sonraki doz tarihi henüz gelmemiş kayıtlardır
/// (REST API: GET /api/evcil-hayvanlar/{id}/asilar, MCP: asi_takvimi).
/// </summary>
public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required, StringLength(80)]
    public string AsiAdi { get; set; } = "";

    public DateOnly YapildigiTarih { get; set; }

    // Tek dozluk aşılarda boş kalabilir.
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(300)]
    public string? Notlar { get; set; }

    // Kaydı kimin girdiği. Üye kendi girdiği kaydı düzenleyip silebilir. Hekimin ya da kliniğin girdiği
    // kayıtlar (ve bu alan eklenmeden önceki null kayıtlar) üye için salt okunurdur. Bkz. AsiServisi.YonetebilirMi.
    public string? EkleyenKullaniciId { get; set; }
    public Kullanici? EkleyenKullanici { get; set; }
}
