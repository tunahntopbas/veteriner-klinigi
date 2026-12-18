namespace VeterinerKlinigi.Data;

/// <summary>
/// Sistemdeki üç rolün adı. Tek yerde sabit olarak tutuluyor, böylece
/// [Authorize(Roles = Roller.Admin)] gibi kullanımlarda yazım hatası yapılmasın.
///
/// Roller:
///   Admin: her şeyi yönetir (klinik, hizmet, hekim, bütün randevular, rapor)
///   Veteriner: kendi randevularını onaylar ya da reddeder, muayene notu girer
///   Uye: hayvan sahibi, kendi hayvanlarını, aşılarını ve randevularını yönetir
/// </summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    // Admin ve veterinerin birlikte yetkili olduğu yerler için: [Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public const string AdminVeyaVeteriner = Admin + "," + Veteriner;
}
