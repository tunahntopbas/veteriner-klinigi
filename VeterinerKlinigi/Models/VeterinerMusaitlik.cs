namespace VeterinerKlinigi.Models;

/// <summary>
/// Hekimin haftalık müsaitlik aralığı. Örnek: Salı 10:00-16:00.
/// Bir hekimin aynı gün birden fazla aralığı olabilir (09:00-12:00 ve 14:00-18:00 gibi).
/// Hayvan sahipleri sadece bu aralıklara randevu alabilir.
/// Kontrol Services/MusaitlikServisi.cs içinde yapılır.
/// </summary>
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DayOfWeek Gun { get; set; }
    public TimeOnly BaslangicSaati { get; set; }
    public TimeOnly BitisSaati { get; set; }
}
