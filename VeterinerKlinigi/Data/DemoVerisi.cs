using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Örnek randevuları, aşıları ve muayene notlarını bugünün tarihine göre yazar.
///
/// İki yerden çağrılır:
///   1) VeriTohumlayici: veritabanı ilk oluşturulurken (OrnekKayitlariYazAsync)
///   2) Sunumdan önce elle:  dotnet run -- --demo-yenile   (YenileAsync)
///      ("--" işaretinden öncesi dotnet'in, sonrası uygulamanın argümanıdır. Bayrak verilmezse bu sınıf çalışmaz.)
///
/// Neden bugüne göre? Sabit tarihli örnek veri birkaç hafta sonra eskir ve "bugünün programı",
/// "sıradaki randevu", "bu ayın cirosu" gibi alanlar boş görünür. Bu yüzden her şey bugünden geriye ve ileriye sayılarak yazılır:
///   - bugün en az 5 randevu (onaylı ve bekleyen, ana sayfa ve hekim paneli dolu görünsün)
///   - yakın geçmişte tamamlanmış randevular ve muayene notları (admin panelindeki ciro ve rapor dolu görünsün)
///   - birer reddedilmiş ve iptal edilmiş randevu (bütün durum filtrelerinde kayıt olsun)
///   - ileriki günlerde bekleyen ve onaylı randevular
///   - 1 gecikmiş aşı ve yaklaşan aşılar
///
/// --demo-yenile ile bütün randevular ve muayene notları silinir, örnek hayvanların aşı kayıtları silinip
/// yeniden yazılır. Kullanıcılar, hekimler, hizmetler, hayvanlar ve MCP anahtarları silinmez.
/// Kayıtlar servis katmanı yerine doğrudan yazılır, çünkü örnek veride geçmiş tarihli tamamlanmış randevu var
/// ve bu "geçmişe randevu alınamaz" kuralına takılırdı.
/// </summary>
public static class DemoVerisi
{
    public const string Bayrak = "--demo-yenile";

    // Örnek hayvanlar (ad, sahibin e-postası). VeriTohumlayici bu adlarla ekliyor.
    private static readonly (string Ad, string Sahip)[] OrnekHayvanlar =
        [("Lokum", "ayse@ornek.com"), ("Kont", "ayse@ornek.com"), ("Kehribar", "mehmet@ornek.com"), ("Mango", "deniz@ornek.com")];

    public static async Task YenileAsync(IServiceProvider servisler)
    {
        using var scope = servisler.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UygulamaDbContext>();

        // Bağlantı koparsa baştan denenir (Data/YenidenDeneme.cs).
        var ozet = await db.YenidenDenenebilirAsync(async () =>
        {
            // Silme ve ekleme tek işlemde yapılır, yarıda hata olursa hiçbir şey değişmez.
            await using var islem = await db.Database.BeginTransactionAsync();

            var hayvanIdleri = await OrnekHayvanIdleriAsync(db);
            await db.MuayeneNotlari.ExecuteDeleteAsync();
            await db.Randevular.ExecuteDeleteAsync();
            await db.AsiKayitlari.Where(a => hayvanIdleri.Contains(a.EvcilHayvanId)).ExecuteDeleteAsync();

            var sonuc = await OrnekKayitlariYazAsync(db);
            if (sonuc is null)
                return null;   // işlem commit edilmez, silinen kayıtlar geri gelir
            await islem.CommitAsync();
            return sonuc;
        });

        Console.WriteLine(ozet is null
            ? "demo-yenile: örnek hekim, hayvan veya hizmetlerden biri bulunamadı (silinmiş ya da adı değişmiş olabilir). Hiçbir şey değiştirilmedi."
            : $"demo-yenile: {ozet} bugüne ({DateTime.Today:dd.MM.yyyy}) göre yeniden yazıldı.");
    }

    /// <summary>Örnek randevu, muayene notu ve aşıları ekler. Gerekli kayıtlardan biri yoksa hiçbir şey eklemez, null döner.</summary>
    public static async Task<string?> OrnekKayitlariYazAsync(UygulamaDbContext db)
    {
        // Gerekli örnek kayıtları bul (tohumlayıcının eklediği adlarla)
        var hizmetler = await db.Hizmetler.ToDictionaryAsync(h => h.Ad);
        var hekimler = await db.Veterinerler.Include(v => v.Kullanici).ToListAsync();
        var hayvanlar = await db.EvcilHayvanlar.Include(h => h.Sahip).ToListAsync();

        Veteriner? Hekim(string ad) => hekimler.FirstOrDefault(v => v.Kullanici?.Email == $"{ad}@patiklinik.com");
        EvcilHayvan? Hayvan(string ad, string sahip) => hayvanlar.FirstOrDefault(h => h.Ad == ad && h.Sahip?.Email == sahip);

        var (elif, can, zeynep) = (Hekim("elif.kaya"), Hekim("can.demir"), Hekim("zeynep.arslan"));
        var (burak, selin, mert) = (Hekim("burak.sahin"), Hekim("selin.aydin"), Hekim("mert.yildiz"));
        var lokum = Hayvan("Lokum", "ayse@ornek.com");
        var kont = Hayvan("Kont", "ayse@ornek.com");
        var kehribar = Hayvan("Kehribar", "mehmet@ornek.com");
        var mango = Hayvan("Mango", "deniz@ornek.com");
        string[] gerekenHizmetler = ["Genel Muayene", "Karma Aşı", "Kuduz Aşısı", "Diş Temizliği", "Tıraş ve Bakım",
                                     "Dermatoloji Muayenesi", "Egzotik Hayvan Muayenesi", "Kısırlaştırma (Dişi)", "Kısırlaştırma (Erkek)"];

        if (elif is null || can is null || zeynep is null || burak is null || selin is null || mert is null
            || lokum is null || kont is null || kehribar is null || mango is null
            || gerekenHizmetler.Any(a => !hizmetler.ContainsKey(a)))
            return null;

        var muayene = hizmetler["Genel Muayene"];
        var karmaAsi = hizmetler["Karma Aşı"];
        var kuduzAsi = hizmetler["Kuduz Aşısı"];
        var dis = hizmetler["Diş Temizliği"];
        var tiras = hizmetler["Tıraş ve Bakım"];
        var derma = hizmetler["Dermatoloji Muayenesi"];
        var egzotik = hizmetler["Egzotik Hayvan Muayenesi"];
        var kisirDisi = hizmetler["Kısırlaştırma (Dişi)"];
        var kisirErkek = hizmetler["Kısırlaştırma (Erkek)"];

        var bugun = DateTime.Today;
        var simdi = DateTime.Now;
        var gun = DateOnly.FromDateTime(bugun);
        var randevular = new List<Randevu>();

        // 1) Bugün
        // Pazar günü klinik kapalı, bu yüzden "bugünün" randevuları Pazartesiye yazılır.
        var programGunu = bugun.DayOfWeek == DayOfWeek.Sunday ? bugun.AddDays(1) : bugun;
        if (programGunu.DayOfWeek == DayOfWeek.Saturday)
        {
            // Cumartesi: Can Demir ve Selin Aydın 10:00-16:00
            randevular.Add(Yap(lokum, muayene, can, programGunu.AddHours(10).AddMinutes(30), RandevuDurumu.Onaylandi, simdi));
            randevular.Add(Yap(mango, egzotik, selin, programGunu.AddHours(11), RandevuDurumu.Onaylandi, simdi));
            randevular.Add(Yap(kehribar, karmaAsi, can, programGunu.AddHours(13), RandevuDurumu.Onaylandi, simdi));
            randevular.Add(Yap(kont, muayene, can, programGunu.AddHours(15), RandevuDurumu.Bekliyor, simdi, "Son günlerde iştahsız."));
        }
        else
        {
            // Hafta içi: Elif Kaya 09:00-12:00 ve 13:00-17:00
            randevular.Add(Yap(lokum, muayene, elif, programGunu.AddHours(9).AddMinutes(30), RandevuDurumu.Onaylandi, simdi));
            randevular.Add(Yap(kehribar, kuduzAsi, elif, programGunu.AddHours(11), RandevuDurumu.Onaylandi, simdi));
            randevular.Add(Yap(kont, karmaAsi, elif, programGunu.AddHours(14), RandevuDurumu.Onaylandi, simdi));
            randevular.Add(Yap(lokum, kuduzAsi, elif, programGunu.AddHours(16), RandevuDurumu.Bekliyor, simdi, "Kontrol için de baksanız iyi olur."));
            // Mango o gün çalışan ikinci hekime yazılır: Salı ve Perşembe Selin Aydın, diğer günler Zeynep Arslan
            randevular.Add(programGunu.DayOfWeek is DayOfWeek.Tuesday or DayOfWeek.Thursday
                ? Yap(mango, egzotik, selin, programGunu.AddHours(10), RandevuDurumu.Onaylandi, simdi)
                : Yap(mango, muayene, zeynep, programGunu.AddHours(10), RandevuDurumu.Onaylandi, simdi));
        }

        // 2) Yakın geçmiş: tamamlanan, reddedilen ve iptal edilen randevular
        // Onceki(n, günler): dünden geriye doğru, verilen günlerden n'incisi (hekimin çalıştığı günler).
        DayOfWeek[] haftaIci = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
        DayOfWeek[] pztCarCum = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday];
        DayOfWeek[] saliPer = [DayOfWeek.Tuesday, DayOfWeek.Thursday];
        DayOfWeek[] salCarPer = [DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday];

        var t1 = Yap(lokum, muayene, elif, Onceki(bugun, 1, haftaIci).AddHours(10), RandevuDurumu.Tamamlandi, simdi);
        t1.MuayeneNotu = Not("Genel durumu iyi", "Diyet mamasına geçiş önerildi", "Kilo takibi yapılmalı. 6 ay sonra kontrol.", t1);
        var t2 = Yap(kont, dis, zeynep, Onceki(bugun, 1, pztCarCum).AddHours(11), RandevuDurumu.Tamamlandi, simdi);
        t2.MuayeneNotu = Not("Diş taşı (2. derece)", "Ultrasonik temizlik yapıldı", "Haftada 3 diş fırçalama önerildi.", t2);
        var t3 = Yap(kehribar, muayene, elif, Onceki(bugun, 2, haftaIci).AddHours(14), RandevuDurumu.Tamamlandi, simdi);
        t3.MuayeneNotu = Not("Sol arka bacakta hafif topallama", "Ağrı kesici, 1 hafta dinlenme", "Düzelmezse röntgen çekilecek.", t3);
        var t4 = Yap(lokum, karmaAsi, elif, Onceki(bugun, 3, haftaIci).AddHours(15), RandevuDurumu.Tamamlandi, simdi);
        var t5 = Yap(mango, egzotik, selin, Onceki(bugun, 1, saliPer).AddHours(10), RandevuDurumu.Tamamlandi, simdi);
        t5.MuayeneNotu = Not("Gagada hafif uzama", "Gaga törpülendi", "Kafese mineral taşı konmalı.", t5);
        var t6 = Yap(kehribar, tiras, mert, Onceki(bugun, 1, salCarPer).AddHours(10), RandevuDurumu.Tamamlandi, simdi);
        var t7 = Yap(kont, kisirErkek, burak, Onceki(bugun, 2, pztCarCum).AddHours(9), RandevuDurumu.Tamamlandi, simdi);
        t7.MuayeneNotu = Not("Kastrasyon", "Operasyon sorunsuz, antibiyotik 5 gün", "10 gün sonra dikiş kontrolü.", t7);
        var reddedilen = Yap(kont, muayene, elif, Onceki(bugun, 2, haftaIci).AddHours(16), RandevuDurumu.Reddedildi, simdi);
        reddedilen.RedNedeni = "Hekim o saatte ameliyatta.";
        var iptal = Yap(lokum, derma, selin, Onceki(bugun, 2, saliPer).AddHours(11), RandevuDurumu.IptalEdildi, simdi, "Tüylerinde dökülme var.");
        randevular.AddRange([t1, t2, t3, t4, t5, t6, t7, reddedilen, iptal]);

        // 3) İleriki günler
        randevular.Add(Yap(kont, dis, zeynep, GunBul(bugun.AddDays(1), DayOfWeek.Wednesday).AddHours(11), RandevuDurumu.Bekliyor, simdi, "Ağız kokusu var."));
        randevular.Add(Yap(kont, tiras, mert, GunBul(bugun.AddDays(1), DayOfWeek.Thursday).AddHours(13), RandevuDurumu.Bekliyor, simdi));
        randevular.Add(Yap(kehribar, muayene, elif, GunBul(bugun.AddDays(1), DayOfWeek.Tuesday).AddHours(14), RandevuDurumu.Onaylandi, simdi));
        randevular.Add(Yap(mango, egzotik, selin, GunBul(bugun.AddDays(1), DayOfWeek.Thursday).AddHours(10), RandevuDurumu.Bekliyor, simdi, "Tüy dökümü arttı."));
        // +2: bugün Pazarsa bugünün randevuları Pazartesiye yazıldığı için bir sonraki Pazartesi seçilir.
        randevular.Add(Yap(lokum, kisirDisi, burak, GunBul(bugun.AddDays(2), DayOfWeek.Monday).AddHours(9), RandevuDurumu.Onaylandi, simdi,
            "Ameliyattan önce 8 saat aç kalacak."));
        db.Randevular.AddRange(randevular);

        // 4) Aşılar: biri gecikmiş, diğerleri yaklaşan
        db.AsiKayitlari.AddRange(
            new AsiKaydi { EvcilHayvanId = lokum.Id, AsiAdi = "Karma Aşı", YapildigiTarih = gun.AddDays(-60), SonrakiDozTarihi = gun.AddDays(305) },
            new AsiKaydi { EvcilHayvanId = lokum.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = gun.AddDays(-20), SonrakiDozTarihi = gun.AddDays(345) },
            new AsiKaydi { EvcilHayvanId = lokum.Id, AsiAdi = "İç Parazit", YapildigiTarih = gun.AddDays(-80), SonrakiDozTarihi = gun.AddDays(10), Notlar = "3 ayda bir tekrar" },
            new AsiKaydi { EvcilHayvanId = kont.Id, AsiAdi = "Karma Aşı", YapildigiTarih = gun.AddDays(-340), SonrakiDozTarihi = gun.AddDays(25) },
            // Gecikmiş: sonraki doz 6 gün önceydi
            new AsiKaydi { EvcilHayvanId = kont.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = gun.AddDays(-371), SonrakiDozTarihi = gun.AddDays(-6), Notlar = "Yıllık doz gecikti" },
            new AsiKaydi { EvcilHayvanId = kehribar.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = gun.AddDays(-100), SonrakiDozTarihi = gun.AddDays(265) },
            new AsiKaydi { EvcilHayvanId = mango.Id, AsiAdi = "İç Parazit", YapildigiTarih = gun.AddDays(-45), SonrakiDozTarihi = gun.AddDays(45) });

        await db.SaveChangesAsync();
        return $"{randevular.Count} randevu, {randevular.Count(r => r.MuayeneNotu is not null)} muayene notu, 7 aşı kaydı";
    }

    private static async Task<List<int>> OrnekHayvanIdleriAsync(UygulamaDbContext db)
    {
        var hayvanlar = await db.EvcilHayvanlar.Include(h => h.Sahip).ToListAsync();
        return hayvanlar.Where(h => OrnekHayvanlar.Contains((h.Ad, h.Sahip?.Email ?? ""))).Select(h => h.Id).ToList();
    }

    // Süre ve ücret hizmetten kopyalanır.
    private static Randevu Yap(EvcilHayvan hayvan, Hizmet hizmet, Veteriner hekim, DateTime baslangic,
        RandevuDurumu durum, DateTime simdi, string? not = null) => new()
    {
        EvcilHayvanId = hayvan.Id, HizmetId = hizmet.Id, VeterinerId = hekim.Id,
        BaslangicZamani = baslangic,
        BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
        SureDakika = hizmet.SureDakika,
        Ucret = hizmet.Ucret,
        Durum = durum,
        SahipNotu = not,
        OlusturmaZamani = baslangic < simdi ? baslangic.AddDays(-3) : simdi
    };

    // Muayene notu, randevu bittikten 15 dakika sonra yazılmış gibi.
    private static MuayeneNotu Not(string teshis, string tedavi, string notlar, Randevu r) =>
        new() { Teshis = teshis, Tedavi = tedavi, Notlar = notlar, YazilmaZamani = r.BitisZamani.AddMinutes(15) };

    // Dünden geriye doğru, verilen haftanın günlerinden n'incisi (n = 1 en yakını).
    private static DateTime Onceki(DateTime bugun, int n, DayOfWeek[] gunler)
    {
        var t = bugun.AddDays(-1);
        for (var bulunan = 0; ; t = t.AddDays(-1))
            if (gunler.Contains(t.DayOfWeek) && ++bulunan == n)
                return t;
    }

    private static DateTime GunBul(DateTime baslangic, DayOfWeek gun)
    {
        var tarih = baslangic.Date;
        while (tarih.DayOfWeek != gun)
            tarih = tarih.AddDays(1);
        return tarih;
    }
}
