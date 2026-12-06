using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// SUNUM İÇİN ÖRNEK VERİYİ BUGÜNE GÖRE YENİLER.
///
/// Çalıştırma:  dotnet run -- --demo-yenile
/// (İki tire "--": öncesi dotnet'in, sonrası uygulamanın argümanı. Bayrak verilmezse bu sınıf hiç çalışmaz.)
///
/// Neden gerekli? Tohumlayıcı (VeriTohumlayici) örnek randevuları veritabanı İLK oluşturulduğu güne göre ekler.
/// Haftalar sonra sunumda "sıradaki randevu", "bugünün programı", "bu ayın cirosu" boş ya da eski görünür.
/// Bu sınıf aynı örnek hayvanlar için randevuları, aşıları ve muayene notlarını bugüne göre baştan yazar:
///   - bugün en az 2 randevu (biri onaylı, biri bekliyor; ana sayfa ve hekim paneli dolu görünür)
///   - bu aydan tamamlanmış randevular ve muayene notları (admin panelindeki ciro ve rapor dolu görünür)
///   - ileriki günlerde bekleyen / onaylı randevular
///   - 1 gecikmiş aşı (sonraki doz tarihi geçmiş) ve yaklaşan aşılar
///
/// DİKKAT: TÜM randevular (ve onlara bağlı muayene notları) silinir; örnek hayvanların (Pamuk, Boncuk, Karabaş)
/// aşı kayıtları silinip yeniden yazılır. Kullanıcılar, hekimler, hizmetler, hayvanlar ve MCP anahtarları kalır.
/// Kayıtlar servis katmanı yerine doğrudan yazılır: örnek veri "geçmiş tarihli tamamlanmış randevu" içerdiği için
/// "geçmişe randevu alınamaz" kuralına takılırdı (tohumlayıcı da aynı yolu kullanır).
/// </summary>
public static class DemoVerisi
{
    public const string Bayrak = "--demo-yenile";

    public static async Task YenileAsync(IServiceProvider servisler)
    {
        using var scope = servisler.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UygulamaDbContext>();

        // ---- Gerekli örnek kayıtları bul (tohumlayıcının eklediği adlarla) ----
        var hizmetler = await db.Hizmetler.ToDictionaryAsync(h => h.Ad);
        var hekimler = await db.Veterinerler.Include(v => v.Kullanici).ToListAsync();
        var hayvanlar = await db.EvcilHayvanlar.Include(h => h.Sahip).ToListAsync();

        Veteriner? Hekim(string eposta) => hekimler.FirstOrDefault(v => v.Kullanici?.Email == eposta);
        EvcilHayvan? Hayvan(string ad, string sahip) => hayvanlar.FirstOrDefault(h => h.Ad == ad && h.Sahip?.Email == sahip);

        var elif = Hekim("elif.kaya@patiklinik.com");
        var can = Hekim("can.demir@patiklinik.com");
        var zeynep = Hekim("zeynep.arslan@patiklinik.com");
        var pamuk = Hayvan("Pamuk", "ayse@ornek.com");
        var boncuk = Hayvan("Boncuk", "ayse@ornek.com");
        var karabas = Hayvan("Karabaş", "mehmet@ornek.com");
        string[] gerekenHizmetler = ["Genel Muayene", "Karma Aşı", "Kuduz Aşısı", "Diş Temizliği"];

        if (elif is null || can is null || zeynep is null || pamuk is null || boncuk is null || karabas is null
            || gerekenHizmetler.Any(a => !hizmetler.ContainsKey(a)))
        {
            Console.WriteLine("demo-yenile: örnek hekim, hayvan veya hizmetlerden biri bulunamadı (silinmiş ya da adı değişmiş olabilir). Hiçbir şey değiştirilmedi.");
            return;
        }

        var muayene = hizmetler["Genel Muayene"];
        var karmaAsi = hizmetler["Karma Aşı"];
        var kuduzAsi = hizmetler["Kuduz Aşısı"];
        var dis = hizmetler["Diş Temizliği"];

        var bugun = DateTime.Today;
        var simdi = DateTime.Now;
        var gun = DateOnly.FromDateTime(bugun);

        // Bağlantı koparsa baştan denenir (Data/YenidenDeneme.cs); aşağıdakiler yalnızca id ve değer okur.
        var randevuSayisi = await db.YenidenDenenebilirAsync(async () =>
        {
            // Silme + ekleme tek işlemde: yarıda hata olursa hiçbir şey değişmemiş olur.
            await using var islem = await db.Database.BeginTransactionAsync();

            // ---- Eskileri sil (muayene notları randevuya bağlı, önce onlar) ----
            await db.MuayeneNotlari.ExecuteDeleteAsync();
            await db.Randevular.ExecuteDeleteAsync();
            var ornekHayvanIdleri = new[] { pamuk.Id, boncuk.Id, karabas.Id };
            await db.AsiKayitlari.Where(a => ornekHayvanIdleri.Contains(a.EvcilHayvanId)).ExecuteDeleteAsync();

            // ---- 1) Bugün: en az 2 randevu ----
            // Bugün hangi hekim çalışıyorsa onunla (Pazar klinik kapalı → bir sonraki iş gününe yazılır ve uyarı verilir).
            var programGunu = bugun;
            if (programGunu.DayOfWeek == DayOfWeek.Sunday)
            {
                programGunu = programGunu.AddDays(1);
                Console.WriteLine("demo-yenile: bugün Pazar (klinik kapalı); 'bugünün' randevuları yarına (Pazartesi) yazıldı.");
            }
            var randevular = new List<Randevu>();
            if (programGunu.DayOfWeek == DayOfWeek.Saturday)
            {
                // Cumartesi: Can Demir 10:00–16:00
                randevular.Add(Yap(pamuk, muayene, can, programGunu.AddHours(10).AddMinutes(30), RandevuDurumu.Onaylandi, simdi));
                randevular.Add(Yap(karabas, karmaAsi, can, programGunu.AddHours(13), RandevuDurumu.Onaylandi, simdi));
                randevular.Add(Yap(boncuk, muayene, can, programGunu.AddHours(15), RandevuDurumu.Bekliyor, simdi, "Son günlerde iştahsız."));
            }
            else
            {
                // Hafta içi: Elif Kaya 09:00–12:00 ve 13:00–17:00
                randevular.Add(Yap(pamuk, muayene, elif, programGunu.AddHours(9).AddMinutes(30), RandevuDurumu.Onaylandi, simdi));
                randevular.Add(Yap(karabas, kuduzAsi, elif, programGunu.AddHours(11), RandevuDurumu.Onaylandi, simdi));
                randevular.Add(Yap(boncuk, karmaAsi, elif, programGunu.AddHours(14), RandevuDurumu.Onaylandi, simdi));
                randevular.Add(Yap(pamuk, kuduzAsi, elif, programGunu.AddHours(16), RandevuDurumu.Bekliyor, simdi, "Kontrol için de baksanız iyi olur."));
            }

            // ---- 2) Bu aydan tamamlanmış randevular + muayene notları ----
            // Dünden geriye en yakın 4 hafta içi gün. Ayın ilk günlerindeyse bir kısmı önceki aya düşer.
            var gecmisGunler = OncekiIsGunleri(bugun, 4);
            var tamam1 = Yap(pamuk, muayene, elif, gecmisGunler[0].AddHours(10), RandevuDurumu.Tamamlandi, simdi);
            tamam1.MuayeneNotu = Not("Genel durumu iyi", "Diyet mamasına geçiş önerildi", "Kilo takibi yapılmalı. 6 ay sonra kontrol.", tamam1);
            var tamam2 = Yap(boncuk, dis, zeynep, gecmisGunler[1].AddHours(11), RandevuDurumu.Tamamlandi, simdi);
            tamam2.MuayeneNotu = Not("Diş taşı (2. derece)", "Ultrasonik temizlik yapıldı", "Haftada 3 diş fırçalama önerildi.", tamam2);
            var tamam3 = Yap(karabas, muayene, elif, gecmisGunler[2].AddHours(14), RandevuDurumu.Tamamlandi, simdi);
            tamam3.MuayeneNotu = Not("Sol arka bacakta hafif topallama", "Ağrı kesici, 1 hafta dinlenme", "Düzelmezse röntgen çekilecek.", tamam3);
            var tamam4 = Yap(pamuk, karmaAsi, elif, gecmisGunler[3].AddHours(15), RandevuDurumu.Tamamlandi, simdi);
            var reddedilen = Yap(boncuk, muayene, elif, gecmisGunler[1].AddHours(16), RandevuDurumu.Reddedildi, simdi);
            reddedilen.RedNedeni = "Hekim o saatte ameliyatta.";
            randevular.AddRange([tamam1, tamam2, tamam3, tamam4, reddedilen]);

            // ---- 3) İleriki günler ----
            var ileriSali = GunBul(bugun.AddDays(1), DayOfWeek.Tuesday);
            var ileriCarsamba = GunBul(bugun.AddDays(1), DayOfWeek.Wednesday);
            randevular.Add(Yap(boncuk, dis, zeynep, ileriCarsamba.AddHours(11), RandevuDurumu.Bekliyor, simdi, "Ağız kokusu var."));
            randevular.Add(Yap(karabas, muayene, elif, ileriSali.AddHours(14), RandevuDurumu.Onaylandi, simdi));
            db.Randevular.AddRange(randevular);

            // ---- 4) Aşılar: biri gecikmiş, ikisi yaklaşan ----
            db.AsiKayitlari.AddRange(
                new AsiKaydi { EvcilHayvanId = pamuk.Id, AsiAdi = "Karma Aşı", YapildigiTarih = gun.AddDays(-60), SonrakiDozTarihi = gun.AddDays(305) },
                new AsiKaydi { EvcilHayvanId = pamuk.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = gun.AddDays(-20), SonrakiDozTarihi = gun.AddDays(345) },
                new AsiKaydi { EvcilHayvanId = pamuk.Id, AsiAdi = "İç Parazit", YapildigiTarih = gun.AddDays(-80), SonrakiDozTarihi = gun.AddDays(10), Notlar = "3 ayda bir tekrar" },
                new AsiKaydi { EvcilHayvanId = boncuk.Id, AsiAdi = "Karma Aşı", YapildigiTarih = gun.AddDays(-340), SonrakiDozTarihi = gun.AddDays(25) },
                // Gecikmiş: sonraki doz 6 gün önceydi
                new AsiKaydi { EvcilHayvanId = boncuk.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = gun.AddDays(-371), SonrakiDozTarihi = gun.AddDays(-6), Notlar = "Yıllık doz gecikti" },
                new AsiKaydi { EvcilHayvanId = karabas.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = gun.AddDays(-100), SonrakiDozTarihi = gun.AddDays(265) });

            await db.SaveChangesAsync();
            await islem.CommitAsync();
            return randevular.Count;
        });

        Console.WriteLine($"demo-yenile: {randevuSayisi} randevu, 4 muayene notu, 6 aşı kaydı bugüne ({gun:dd.MM.yyyy}) göre yeniden yazıldı.");
    }

    // Süre ve ücret hizmetten kopyalanır (ÖDEV 4.3), tohumlayıcıdaki gibi.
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

    // Dünden geriye doğru en yakın hafta içi günler (en yeniden eskiye).
    private static List<DateTime> OncekiIsGunleri(DateTime bugun, int adet)
    {
        var bulunan = new List<DateTime>();
        for (var t = bugun.AddDays(-1); bulunan.Count < adet; t = t.AddDays(-1))
            if (t.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                bulunan.Add(t);
        // Elif Pzt–Cum, Zeynep Pzt/Çar/Cum çalışır. 2. sıradaki gün tamam2 (Zeynep) için kullanılıyor;
        // o gün Zeynep'in günü değilse, Zeynep'in çalıştığı bir günle yer değiştir.
        static bool ZeynepCalisir(DateTime t) => t.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Wednesday or DayOfWeek.Friday;
        if (!ZeynepCalisir(bulunan[1]))
        {
            var i = bulunan.FindIndex(ZeynepCalisir);
            if (i >= 0)
                (bulunan[1], bulunan[i]) = (bulunan[i], bulunan[1]);
        }
        return bulunan;
    }

    private static DateTime GunBul(DateTime baslangic, DayOfWeek gun)
    {
        var tarih = baslangic.Date;
        while (tarih.DayOfWeek != gun)
            tarih = tarih.AddDays(1);
        return tarih;
    }
}
