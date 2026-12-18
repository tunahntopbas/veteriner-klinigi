using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Kliniğin kendisi: adı, adresi, telefonu, çalışma saatleri ve sunduğu hizmetler.
/// Şu an tek klinik var ama tablolar birden fazla kliniğe uygun
/// (Hizmet ve Veteriner kayıtları KlinikId ile bir kliniğe bağlı).
/// Kliniği sadece admin düzenleyebilir.
/// </summary>
public class Klinik
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Ad { get; set; } = "";

    [StringLength(300)]
    public string? Adres { get; set; }

    [StringLength(30)]
    public string? Telefon { get; set; }

    // İlişkiler
    // Kliniğin haftanın her günü için bir çalışma saati kaydı var (bire çok).
    public List<CalismaSaati> CalismaSaatleri { get; set; } = [];

    // Kliniğin sunduğu hizmetler (bire çok).
    public List<Hizmet> Hizmetler { get; set; } = [];

    // Klinikte çalışan hekimler (bire çok).
    public List<Veteriner> Veterinerler { get; set; } = [];
}
