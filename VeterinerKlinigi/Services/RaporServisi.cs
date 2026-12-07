using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Raporlar.
/// ÖDEV 5.2 — "Hizmet türüne göre randevu sayısı ve ciro raporu" (LINQ GroupBy).
/// Ek (04.12): aynı rapor hekime göre de kırılır (GROUP BY VeterinerId).
/// Kullanan: GET /api/raporlar/hizmet-ozeti ve /api/raporlar/hekim-ozeti (Admin)
///           → Admin panelindeki rapor sayfası jQuery ile ikisini birlikte çağırır.
/// </summary>
public interface IRaporServisi
{
    Task<List<HizmetOzeti>> HizmetOzetiAsync(DateOnly baslangic, DateOnly bitis);
    Task<List<HekimRaporSatiri>> HekimOzetiAsync(DateOnly baslangic, DateOnly bitis);
}

public record HizmetOzeti(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Ciro,
    decimal OrtalamaUcret, int FarkliHayvanSayisi);
public record HekimRaporSatiri(int VeterinerId, string HekimAdi, int RandevuSayisi, int TamamlananSayisi, int ToplamDakika, decimal Ciro);

public class RaporServisi : IRaporServisi
{
    private readonly UygulamaDbContext _db;

    public RaporServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    // İki raporun ortak filtresi: tarih aralığı (bitiş günü DAHİL), reddedilen ve iptal edilenler hariç.
    private IQueryable<Randevu> SayilanRandevular(DateOnly baslangic, DateOnly bitis)
    {
        var bas = baslangic.ToDateTime(TimeOnly.MinValue);
        var bit = bitis.ToDateTime(TimeOnly.MinValue).AddDays(1);
        return _db.Randevular
            .Where(r => r.BaslangicZamani >= bas && r.BaslangicZamani < bit
                        && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);
    }

    public async Task<List<HizmetOzeti>> HizmetOzetiAsync(DateOnly baslangic, DateOnly bitis)
    {
        // LINQ → SQL: WHERE + GROUP BY + COUNT + SUM + AVG + COUNT(DISTINCT) tek sorguda, veritabanında çalışır.
        //   SELECT "HizmetId", h."Ad", COUNT(*), COUNT(*) FILTER (...), SUM(...), AVG("Ucret"), COUNT(DISTINCT "EvcilHayvanId") ... GROUP BY ...
        // Reddedilen ve iptal edilen randevular sayılmaz.
        // Ciro = sadece TAMAMLANAN randevuların (randevu anındaki) ücretleri.
        var gruplar = await SayilanRandevular(baslangic, bitis)
            .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad })
            .Select(g => new
            {
                g.Key.HizmetId,
                g.Key.Ad,
                Toplam = g.Count(),
                Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                // Koşullu toplam: tamamlandıysa ücreti, değilse 0 ekle → SQL'de SUM(CASE WHEN ...)
                Ciro = g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m),
                // Ortalama: randevu anında kopyalanan ücretlerin ortalaması. Hizmetin fiyatı aralık içinde
                // değiştiyse liste fiyatından farklı çıkar (ÖDEV 4.3: ücret randevuya kopyalanır).
                OrtalamaUcret = g.Average(r => r.Ucret),
                // Distinct: aynı hayvan aynı hizmeti birden çok kez almışsa bir kez sayılır → COUNT(DISTINCT ...)
                FarkliHayvan = g.Select(r => r.EvcilHayvanId).Distinct().Count()
            })
            .ToListAsync();

        // Sıralama ve record'a dönüştürme bellekte (veri zaten gruplanmış, birkaç satır).
        return gruplar
            .Select(g => new HizmetOzeti(g.HizmetId, g.Ad, g.Toplam, g.Tamamlanan, g.Ciro,
                                         Math.Round(g.OrtalamaUcret, 2), g.FarkliHayvan))
            .OrderByDescending(o => o.Ciro).ThenByDescending(o => o.RandevuSayisi)
            .ToList();
    }

    /// <summary>
    /// Hekime göre kırılım: her hekimin randevu sayısı, tamamlanan sayısı, toplam muayene süresi ve cirosu.
    /// Kurallar hizmet raporuyla aynı (aynı filtre). Toplam dakika = randevulara ayrılan süre;
    /// hekimin o aralıkta ne kadar dolu olduğunu gösterir. Hiç randevusu olmayan hekim listede çıkmaz.
    /// </summary>
    public async Task<List<HekimRaporSatiri>> HekimOzetiAsync(DateOnly baslangic, DateOnly bitis)
    {
        // Bu sorgu bilerek QUERY SYNTAX ile yazıldı (hizmet raporu METHOD SYNTAX). İkisi de aynı SQL'e çevrilir:
        //   from … group … by … into g select …  ≡  .GroupBy(…).Select(g => …)
        // "group by … into g" grubu g adıyla devam ettirir; select'te g.Key ve g üzerinde Count/Sum kullanılır.
        var sorgu =
            from r in SayilanRandevular(baslangic, bitis)
            group r by new { r.VeterinerId, r.Veteriner!.AdSoyad } into g
            select new
            {
                g.Key.VeterinerId,
                g.Key.AdSoyad,
                Toplam = g.Count(),
                Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                Dakika = g.Sum(r => r.SureDakika),
                Ciro = g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)
            };
        var gruplar = await sorgu.ToListAsync();     // sorgu burada çalışır (deferred execution)

        return (from g in gruplar
                orderby g.Toplam descending, g.Ciro descending
                select new HekimRaporSatiri(g.VeterinerId, g.AdSoyad, g.Toplam, g.Tamamlanan, g.Dakika, g.Ciro))
            .ToList();
    }
}
