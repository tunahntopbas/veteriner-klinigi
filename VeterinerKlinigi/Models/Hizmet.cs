using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Kliniğin sunduğu bir hizmet: muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım gibi.
/// Her hizmetin süresi ve ücreti var. SureDakika randevu çakışma hesabında kullanılır.
/// </summary>
public class Hizmet
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required, StringLength(100)]
    public string Ad { get; set; } = "";

    [StringLength(500)]
    public string? Aciklama { get; set; }

    // Hizmetin kaç dakika sürdüğü. Randevunun bitiş saati başlangıç saatine bu süre eklenerek bulunur.
    public int SureDakika { get; set; }

    // Para için decimal kullanıyoruz, double yuvarlama hatası yapar.
    // numeric(10,2): en fazla 99.999.999,99 TL, virgülden sonra 2 hane.
    [Column(TypeName = "numeric(10,2)")]
    public decimal Ucret { get; set; }

    // Pasif hizmet yeni randevuda seçilemez ama eski randevular bozulmaz.
    public bool Aktif { get; set; } = true;

    // Bu hizmeti verebilen hekimler (çoka çok). Ara tabloyu EF Core kendisi oluşturur.
    public List<Veteriner> Veterinerler { get; set; } = [];
}
