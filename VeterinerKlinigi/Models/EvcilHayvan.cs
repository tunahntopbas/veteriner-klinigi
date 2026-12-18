using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Sahibin kaydettiği evcil hayvan. Bir sahip birden fazla hayvan kaydedebilir (SahipId ile Kullanici'ya bağlı).
/// Hayvanın türü, ırkı, doğum tarihi ve kilosu tutulur.
/// </summary>
public class EvcilHayvan
{
    public int Id { get; set; }

    // Hayvanın sahibi (AspNetUsers.Id). Yetki kontrolleri bu alana bakar,
    // bir üye sadece SahipId'si kendisi olan hayvanları görebilir.
    [Required]
    public string SahipId { get; set; } = "";
    public Kullanici? Sahip { get; set; }

    [Required, StringLength(50)]
    public string Ad { get; set; } = "";

    // Kedi, köpek, kuş, tavşan gibi
    [Required, StringLength(40)]
    public string Tur { get; set; } = "";

    [StringLength(60)]
    public string? Irk { get; set; }

    // DateOnly sadece tarih tutar. PostgreSQL'de "date" sütunu olur.
    public DateOnly DogumTarihi { get; set; }

    // kg cinsinden, isteğe bağlı. numeric(6,2) olduğu için 9999,99 kg'a kadar.
    [Column(TypeName = "numeric(6,2)")]
    public decimal? Kilo { get; set; }

    public DateTime KayitZamani { get; set; }

    // ---- İlişkiler ----
    public List<AsiKaydi> AsiKayitlari { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}
