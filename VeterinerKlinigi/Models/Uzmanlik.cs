using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Hekim uzmanlık alanı: küçük hayvan, egzotik hayvan, cerrahi, dermatoloji gibi.
/// Ayrı bir tablo yaptık ki admin yeni uzmanlık ekleyebilsin ve
/// bir hekime birden fazla uzmanlık verilebilsin (çoka çok).
/// </summary>
public class Uzmanlik
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Ad { get; set; } = "";

    public List<Veteriner> Veterinerler { get; set; } = [];
}
