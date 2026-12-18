namespace VeterinerKlinigi.Models;

/// <summary>
/// Randevunun hangi aşamada olduğu.
///
/// Randevu "Bekliyor" durumunda oluşur, admin ya da ilgili veteriner onaylar veya reddeder.
///
/// İzin verilen geçişler (Services/RandevuServisi.cs):
///   Bekliyor: Onaylandi, Reddedildi ya da IptalEdildi olabilir (sahip iptal edebilir)
///   Onaylandi: Tamamlandi ya da IptalEdildi olabilir
///   Reddedildi, Tamamlandi ve IptalEdildi son durumdur, değişmez
///
/// Veritabanında sayı olarak saklanır (Bekliyor = 0 ...). Bu yüzden sıra değiştirilmemeli.
/// </summary>
public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}
