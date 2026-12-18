using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Klinik bilgileri ve çalışma saatleri. Sistemde tek bir klinik kaydı var.
/// Düzenleme yetkisi controller'daki [Authorize(Roles = Admin)] ile verilir.
/// </summary>
public interface IKlinikServisi
{
    Task<Klinik> GetirAsync();
    Task<IslemSonucu> GuncelleAsync(string ad, string? adres, string? telefon, List<CalismaSaati> saatler);
}

public class KlinikServisi : IKlinikServisi
{
    private readonly UygulamaDbContext _db;

    public KlinikServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<Klinik> GetirAsync() =>
        await _db.Klinikler
            .Include(k => k.CalismaSaatleri.OrderBy(c => c.Gun))
            // Tek klinik olduğu için Single kullanıyoruz. Tabloda tam bir satır yoksa hata verir.
            // First kullansaydık ikinci bir klinik sessizce yok sayılırdı.
            .SingleAsync();

    public async Task<IslemSonucu> GuncelleAsync(string ad, string? adres, string? telefon, List<CalismaSaati> saatler)
    {
        // Her açık gün için açılış saati kapanıştan önce olmalı.
        foreach (var s in saatler.Where(s => !s.Kapali))
        {
            if (s.AcilisSaati >= s.KapanisSaati)
                return IslemSonucu.Basarisiz($"{GunAdlari.Ad(s.Gun)}: açılış saati kapanıştan önce olmalı.");
        }

        var klinik = await GetirAsync();

        // Kapatılan gün ya da daraltılan saatler yüzünden dışarıda kalan ileri tarihli bekleyen ya da onaylı
        // randevu varsa kaydetmiyoruz. Önce o randevuların iptal edilmesi ya da reddedilmesi gerekir.
        var disaridaKalan = await SaatDisiRandevuSayisiAsync(klinik, saatler);
        if (disaridaKalan.Sayi > 0)
            return IslemSonucu.Basarisiz(
                $"Yeni çalışma saatlerinin dışında kalan ileri tarihli {disaridaKalan.Sayi} bekleyen/onaylı randevu var " +
                $"({string.Join(", ", disaridaKalan.Gunler.Select(GunAdlari.Ad))}). Saatleri değiştirmeden önce bu randevuları iptal edin veya reddedin.");

        klinik.Ad = ad;
        klinik.Adres = adres;
        klinik.Telefon = telefon;

        foreach (var yeni in saatler)
        {
            var mevcut = klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == yeni.Gun);
            if (mevcut is null)
            {
                klinik.CalismaSaatleri.Add(new CalismaSaati
                {
                    Gun = yeni.Gun, AcilisSaati = yeni.AcilisSaati, KapanisSaati = yeni.KapanisSaati, Kapali = yeni.Kapali
                });
            }
            else
            {
                mevcut.AcilisSaati = yeni.AcilisSaati;
                mevcut.KapanisSaati = yeni.KapanisSaati;
                mevcut.Kapali = yeni.Kapali;
            }
        }

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Formda gelmeyen gün eski hâliyle kalır, gelen gün yeni saatleriyle kontrol edilir.
    // Gün ve saat karşılaştırması SQL'e çevrilemediği için ileri tarihli randevular belleğe alınıp orada sayılıyor.
    private async Task<(int Sayi, List<DayOfWeek> Gunler)> SaatDisiRandevuSayisiAsync(Klinik klinik, List<CalismaSaati> yeniSaatler)
    {
        var gecerli = klinik.CalismaSaatleri.ToDictionary(c => c.Gun);
        foreach (var yeni in yeniSaatler)
            gecerli[yeni.Gun] = yeni;

        var simdi = DateTime.Now;
        var ileriRandevular = await _db.Randevular
            .Where(r => r.BaslangicZamani > simdi
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var disarida = ileriRandevular.Where(r =>
        {
            if (!gecerli.TryGetValue(r.BaslangicZamani.DayOfWeek, out var gun) || gun.Kapali)
                return true;
            return TimeOnly.FromDateTime(r.BaslangicZamani) < gun.AcilisSaati
                   || TimeOnly.FromDateTime(r.BitisZamani) > gun.KapanisSaati;
        }).ToList();

        var gunler = disarida.Select(r => r.BaslangicZamani.DayOfWeek).Distinct()
            .OrderBy(g => Array.IndexOf(GunAdlari.HaftaSirasi, g)).ToList();
        return (disarida.Count, gunler);
    }
}

/// <summary>DayOfWeek değerini Türkçe gün adına çevirir. Görünümlerde ve hata mesajlarında kullanılır.</summary>
public static class GunAdlari
{
    // Pazartesiden başlayan sıra (DayOfWeek.Sunday = 0 olduğu için ayrıca sıralıyoruz).
    public static readonly DayOfWeek[] HaftaSirasi =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public static string Ad(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };
}
