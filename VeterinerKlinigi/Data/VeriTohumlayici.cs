using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Uygulama ilk açıldığında veritabanını hazırlar (seed):
///   1) Bekleyen migration'ları uygular (tablolar yoksa oluşturur)
///   2) Üç rolü oluşturur (Admin, Veteriner, Uye)
///   3) Admin hesabını oluşturur
///   4) Örnek klinik, hizmet, uzmanlık, 6 hekim, 3 üye ve 4 hayvan ekler. Aşıları ve randevuları DemoVerisi yazar.
///
/// Her adımda kayıt zaten var mı diye bakılır, böylece uygulama her açıldığında
/// aynı kayıtlar ikinci kez eklenmez.
///
/// Program.cs'te app.Run()'dan önce çağrılır.
/// </summary>
public static class VeriTohumlayici
{
    // Admin girişi: ogrencinumarasi@sakarya.edu.tr / sau
    public const string AdminEposta = "g221210024@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    // Örnek hesapların ortak parolaları (README'deki "Demo Hesapları" bölümünde yazılı).
    private const string VeterinerSifre = "Veteriner1!";
    private const string UyeSifre = "Uye12345!";

    public static async Task TohumlaAsync(IServiceProvider servisler)
    {
        // Scoped servisleri (DbContext, UserManager) uygulama başlarken kullanabilmek için
        // geçici bir scope açıyoruz. Normalde her HTTP isteği kendi scope'unu açar.
        using var scope = servisler.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var kullaniciYoneticisi = scope.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();
        var rolYoneticisi = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // 1) dotnet ef database update komutunun koddaki karşılığı.
        await db.Database.MigrateAsync();

        // 2) Roller
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        // 3) Admin
        await AdminOlusturAsync(kullaniciYoneticisi);

        // 4) Örnek veriler. Klinik zaten varsa hiçbiri tekrar eklenmez.
        if (await db.Klinikler.AnyAsync())
            return;

        await OrnekVerileriEkleAsync(db, kullaniciYoneticisi);
    }

    /// <summary>
    /// "sau" parolası Identity'nin parola kuralına (en az 6 karakter, büyük harf, rakam, sembol)
    /// uymuyor. Kuralı herkes için gevşetmek yerine sadece bu hesabın parolasını
    /// PasswordHasher ile hash'leyip doğrudan yazıyoruz. Kayıt sayfasından gelen
    /// üyeler yine güçlü parola kuralına uymak zorunda.
    /// </summary>
    private static async Task AdminOlusturAsync(UserManager<Kullanici> kullaniciYoneticisi)
    {
        if (await kullaniciYoneticisi.FindByEmailAsync(AdminEposta) is not null)
            return;

        var admin = new Kullanici
        {
            UserName = AdminEposta,
            Email = AdminEposta,
            EmailConfirmed = true,
            AdSoyad = "Klinik Yöneticisi"
        };

        // Parolanın kendisi değil hash'i saklanır, geri çevrilemez.
        admin.PasswordHash = new PasswordHasher<Kullanici>().HashPassword(admin, AdminSifre);

        // Parola vermeden CreateAsync çağırınca parola kuralı çalışmaz, hash olduğu gibi kaydedilir.
        await kullaniciYoneticisi.CreateAsync(admin);
        await kullaniciYoneticisi.AddToRoleAsync(admin, Roller.Admin);
    }

    private static async Task<Kullanici> KullaniciOlusturAsync(
        UserManager<Kullanici> kullaniciYoneticisi, string eposta, string adSoyad, string sifre, string rol)
    {
        var kullanici = new Kullanici { UserName = eposta, Email = eposta, EmailConfirmed = true, AdSoyad = adSoyad };
        var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded)
            throw new InvalidOperationException($"{eposta} oluşturulamadı: " +
                string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        await kullaniciYoneticisi.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }

    private static async Task OrnekVerileriEkleAsync(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        // ---------------- Klinik ve çalışma saatleri ----------------
        var klinik = new Klinik
        {
            Ad = "Pati Veteriner Kliniği",
            Adres = "Serdivan, Sakarya",
            Telefon = "0264 000 00 00"
        };
        for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
            klinik.CalismaSaatleri.Add(new CalismaSaati { Gun = gun, AcilisSaati = new(9, 0), KapanisSaati = new(18, 0) });
        klinik.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Saturday, AcilisSaati = new(10, 0), KapanisSaati = new(16, 0) });
        klinik.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Sunday, AcilisSaati = new(0, 0), KapanisSaati = new(0, 0), Kapali = true });

        // ---------------- Hizmetler (süre ve ücret) ----------------
        Hizmet H(string ad, int sure, decimal ucret, string aciklama) =>
            new() { Ad = ad, SureDakika = sure, Ucret = ucret, Aciklama = aciklama, Klinik = klinik };

        var muayene = H("Genel Muayene", 30, 600, "Genel sağlık kontrolü ve fizik muayene");
        var karmaAsi = H("Karma Aşı", 20, 450, "Kedi/köpek karma aşı uygulaması");
        var kuduzAsi = H("Kuduz Aşısı", 15, 350, "Yıllık kuduz aşısı");
        var kisirDisi = H("Kısırlaştırma (Dişi)", 120, 4500, "Ovariohisterektomi operasyonu");
        var kisirErkek = H("Kısırlaştırma (Erkek)", 60, 3000, "Kastrasyon operasyonu");
        var dis = H("Diş Temizliği", 60, 2000, "Ultrasonik diş taşı temizliği");
        var tiras = H("Tıraş ve Bakım", 90, 1200, "Yıkama, tıraş, tırnak kesimi");
        var derma = H("Dermatoloji Muayenesi", 40, 900, "Deri ve tüy problemleri");
        var egzotik = H("Egzotik Hayvan Muayenesi", 40, 800, "Kuş, sürüngen, kemirgen muayenesi");
        db.Hizmetler.AddRange(muayene, karmaAsi, kuduzAsi, kisirDisi, kisirErkek, dis, tiras, derma, egzotik);

        // ---------------- Uzmanlık alanları ----------------
        var kucukHayvan = new Uzmanlik { Ad = "Küçük Hayvan" };
        var egzotikU = new Uzmanlik { Ad = "Egzotik Hayvan" };
        var cerrahi = new Uzmanlik { Ad = "Cerrahi" };
        var dermatoloji = new Uzmanlik { Ad = "Dermatoloji" };
        var disHekimligi = new Uzmanlik { Ad = "Diş Hekimliği" };
        db.Uzmanliklar.AddRange(kucukHayvan, egzotikU, cerrahi, dermatoloji, disHekimligi);

        // ---------------- Hekimler ----------------
        var elifK = await KullaniciOlusturAsync(kullaniciYoneticisi, "elif.kaya@patiklinik.com", "Elif Kaya", VeterinerSifre, Roller.Veteriner);
        var canK = await KullaniciOlusturAsync(kullaniciYoneticisi, "can.demir@patiklinik.com", "Can Demir", VeterinerSifre, Roller.Veteriner);
        var zeynepK = await KullaniciOlusturAsync(kullaniciYoneticisi, "zeynep.arslan@patiklinik.com", "Zeynep Arslan", VeterinerSifre, Roller.Veteriner);

        var elif = new Veteriner
        {
            Klinik = klinik, KullaniciId = elifK.Id, AdSoyad = "Elif Kaya", Unvan = "Uzm. Vet. Hek.",
            Uzmanliklar = [kucukHayvan, cerrahi],
            Hizmetler = [muayene, karmaAsi, kuduzAsi, kisirDisi, kisirErkek]
        };
        // Öğle arası olsun diye aynı gün iki aralık var: 09-12 ve 13-17
        for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
        {
            elif.Musaitlikler.Add(new VeterinerMusaitlik { Gun = gun, BaslangicSaati = new(9, 0), BitisSaati = new(12, 0) });
            elif.Musaitlikler.Add(new VeterinerMusaitlik { Gun = gun, BaslangicSaati = new(13, 0), BitisSaati = new(17, 0) });
        }

        var can = new Veteriner
        {
            Klinik = klinik, KullaniciId = canK.Id, AdSoyad = "Can Demir", Unvan = "Vet. Hek.",
            Uzmanliklar = [egzotikU, dermatoloji],
            Hizmetler = [muayene, karmaAsi, derma, egzotik]
        };
        foreach (var gun in new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday })
            can.Musaitlikler.Add(new VeterinerMusaitlik { Gun = gun, BaslangicSaati = new(10, 0), BitisSaati = new(16, 0) });

        var zeynep = new Veteriner
        {
            Klinik = klinik, KullaniciId = zeynepK.Id, AdSoyad = "Zeynep Arslan", Unvan = "Vet. Hek.",
            Uzmanliklar = [kucukHayvan, disHekimligi],
            Hizmetler = [muayene, dis, tiras, kuduzAsi]
        };
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday })
            zeynep.Musaitlikler.Add(new VeterinerMusaitlik { Gun = gun, BaslangicSaati = new(9, 0), BitisSaati = new(18, 0) });
        zeynep.Musaitlikler.Add(new VeterinerMusaitlik { Gun = DayOfWeek.Saturday, BaslangicSaati = new(10, 0), BitisSaati = new(14, 0) });

        // Burak Şahin: cerrahi ağırlıklı, Pazartesi, Çarşamba, Cuma 09-17
        var burak = await HekimOlusturAsync(kullaniciYoneticisi, klinik, "burak.sahin@patiklinik.com", "Burak Şahin", "Uzm. Vet. Hek.",
            [cerrahi, kucukHayvan], [muayene, kisirDisi, kisirErkek],
            (DayOfWeek.Monday, 9, 17), (DayOfWeek.Wednesday, 9, 17), (DayOfWeek.Friday, 9, 17));
        // Selin Aydın: deri ve egzotik hastalar, Salı ve Perşembe 09-17, Cumartesi 10-16
        var selin = await HekimOlusturAsync(kullaniciYoneticisi, klinik, "selin.aydin@patiklinik.com", "Selin Aydın", "Vet. Hek.",
            [dermatoloji, egzotikU], [muayene, derma, egzotik],
            (DayOfWeek.Tuesday, 9, 17), (DayOfWeek.Thursday, 9, 17), (DayOfWeek.Saturday, 10, 16));
        // Mert Yıldız: diş ve bakım, Salı, Çarşamba, Perşembe 10-18
        var mert = await HekimOlusturAsync(kullaniciYoneticisi, klinik, "mert.yildiz@patiklinik.com", "Mert Yıldız", "Vet. Hek.",
            [disHekimligi, kucukHayvan], [muayene, dis, tiras, karmaAsi],
            (DayOfWeek.Tuesday, 10, 18), (DayOfWeek.Wednesday, 10, 18), (DayOfWeek.Thursday, 10, 18));

        db.Veterinerler.AddRange(elif, can, zeynep, burak, selin, mert);

        // ---------------- Üyeler ve hayvanlar ----------------
        var ayse = await KullaniciOlusturAsync(kullaniciYoneticisi, "ayse@ornek.com", "Ayşe Yılmaz", UyeSifre, Roller.Uye);
        var mehmet = await KullaniciOlusturAsync(kullaniciYoneticisi, "mehmet@ornek.com", "Mehmet Öz", UyeSifre, Roller.Uye);
        var deniz = await KullaniciOlusturAsync(kullaniciYoneticisi, "deniz@ornek.com", "Deniz Kara", UyeSifre, Roller.Uye);

        var simdi = DateTime.Now;
        EvcilHayvan Hayvan(Kullanici sahip, string ad, string tur, string irk, DateOnly dogum, decimal kilo) =>
            new() { SahipId = sahip.Id, Ad = ad, Tur = tur, Irk = irk, DogumTarihi = dogum, Kilo = kilo, KayitZamani = simdi };

        // Ayşe'nin iki hayvanı (sunumda üye olarak bu hesapla giriliyor)
        db.EvcilHayvanlar.AddRange(
            Hayvan(ayse, "Lokum", "Kedi", "British Shorthair", new DateOnly(2021, 6, 14), 4.8m),
            Hayvan(ayse, "Kont", "Köpek", "Beagle", new DateOnly(2019, 3, 22), 12.4m),
            Hayvan(mehmet, "Kehribar", "Köpek", "Kangal", new DateOnly(2018, 11, 5), 46m),
            Hayvan(deniz, "Mango", "Kuş", "Muhabbet Kuşu", new DateOnly(2023, 5, 2), 0.04m));

        await db.SaveChangesAsync();

        // ---------------- Aşılar, randevular ve muayene notları ----------------
        // Bugünün tarihine göre yazılır. Sunumdan önce "dotnet run -- --demo-yenile" ile yenilenebilir.
        await DemoVerisi.OrnekKayitlariYazAsync(db);
    }

    // Hekim, giriş hesabı ve haftalık müsaitlik (gün, başlangıç saati, bitiş saati).
    private static async Task<Veteriner> HekimOlusturAsync(UserManager<Kullanici> kullaniciYoneticisi, Klinik klinik,
        string eposta, string adSoyad, string unvan, List<Uzmanlik> uzmanliklar, List<Hizmet> hizmetler,
        params (DayOfWeek Gun, int Bas, int Bit)[] araliklar)
    {
        var hesap = await KullaniciOlusturAsync(kullaniciYoneticisi, eposta, adSoyad, VeterinerSifre, Roller.Veteriner);
        var hekim = new Veteriner
        {
            Klinik = klinik, KullaniciId = hesap.Id, AdSoyad = adSoyad, Unvan = unvan,
            Uzmanliklar = uzmanliklar, Hizmetler = hizmetler
        };
        foreach (var (gun, bas, bit) in araliklar)
            hekim.Musaitlikler.Add(new VeterinerMusaitlik { Gun = gun, BaslangicSaati = new(bas, 0), BitisSaati = new(bit, 0) });
        return hekim;
    }
}
