using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Bir hayvan için, bir hekimden, bir hizmet için alınan randevu.
/// Hizmet, süre, ücret, hekim, hayvan ve tarih/saat bilgileri saklanır.
///
/// Süre ve ücret neden hizmetten kopyalanıyor? Admin yarın muayene ücretini 500'den 600'e
/// çıkarırsa geçen ayki randevunun ücreti 600 görünmemeli, ciro raporu da bozulmamalı.
/// Bu yüzden randevu alındığı andaki süre ve ücret randevunun kendi satırına yazılır.
///
/// Tarihler klinik yerel saatidir, PostgreSQL'de "timestamp without time zone" olarak tutulur.
/// BitisZamani da saklanıyor (başlangıç + süre), böylece çakışma sorgusu kolaylaşıyor.
/// </summary>
public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }

    // Randevu alındığı andaki süre ve ücret (hizmetten kopyalanır).
    public int SureDakika { get; set; }

    [Column(TypeName = "numeric(10,2)")]
    public decimal Ucret { get; set; }

    // Yeni randevu her zaman Bekliyor ile başlar.
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Sahibin randevu alırken yazdığı not ("iştahsız, 2 gündür halsiz" gibi)
    [StringLength(500)]
    public string? SahipNotu { get; set; }

    // Reddedilirse nedeni, sahip görebilsin diye.
    [StringLength(300)]
    public string? RedNedeni { get; set; }

    public DateTime OlusturmaZamani { get; set; }

    // Tamamlanan randevunun muayene notu (en fazla bir tane).
    public MuayeneNotu? MuayeneNotu { get; set; }
}
