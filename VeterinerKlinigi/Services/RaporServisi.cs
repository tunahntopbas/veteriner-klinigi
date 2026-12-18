using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Raporlar: hizmet türüne göre randevu sayısı ve ciro (LINQ GroupBy).
/// Aynı rapor hekime göre de çıkarılır (GROUP BY VeterinerId).
/// GET /api/raporlar/hizmet-ozeti ve /api/raporlar/hekim-ozeti uçları bu servisi kullanır.
/// Admin panelindeki rapor sayfası ikisini jQuery ile birlikte çağırır.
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

    // İki raporun ortak filtresi: tarih aralığı (bitiş günü dahil), reddedilen ve iptal edilenler hariç.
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
        // Bu LINQ sorgusu tek bir SQL'e çevrilir ve veritabanında çalışır (WHERE, GROUP BY, COUNT, SUM, AVG, COUNT DISTINCT):
        //   SELECT "HizmetId", h."Ad", COUNT(*), COUNT(*) FILTER (...), SUM(...), AVG("Ucret"), COUNT(DISTINCT "EvcilHayvanId") ... GROUP BY ...
        // Reddedilen ve iptal edilen randevular sayılmaz.
        // Ciro sadece tamamlanan randevuların, randevu alınırken kaydedilen ücretlerinden hesaplanır.
        var gruplar = await SayilanRandevular(baslangic, bitis)
            .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad })
            .Select(g => new
            {
                g.Key.HizmetId,
                g.Key.Ad,
                Toplam = g.Count(),
                Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                // Tamamlandıysa ücreti, değilse 0 ekle. SQL'de SUM(CASE WHEN ...) olur.
                Ciro = g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m),
                // Ortalama ücret, randevulara kopyalanan ücretlerin ortalamasıdır. Hizmetin fiyatı bu aralıkta
                // değiştiyse liste fiyatından farklı çıkabilir.
                OrtalamaUcret = g.Average(r => r.Ucret),
                // Aynı hayvan aynı hizmeti birkaç kez almışsa bir kez sayılır. SQL'de COUNT(DISTINCT ...) olur.
                FarkliHayvan = g.Select(r => r.EvcilHayvanId).Distinct().Count()
            })
            .ToListAsync();

        // Sıralama ve dönüştürme bellekte yapılır, veri zaten gruplanmış ve az satır var.
        return gruplar
            .Select(g => new HizmetOzeti(g.HizmetId, g.Ad, g.Toplam, g.Tamamlanan, g.Ciro,
                                         Math.Round(g.OrtalamaUcret, 2), g.FarkliHayvan))
            .OrderByDescending(o => o.Ciro).ThenByDescending(o => o.RandevuSayisi)
            .ToList();
    }

    /// <summary>
    /// Hekime göre rapor: her hekimin randevu sayısı, tamamlanan sayısı, toplam süresi ve cirosu.
    /// Filtre hizmet raporuyla aynı. Toplam dakika, randevulara ayrılan süredir ve hekimin
    /// o aralıkta ne kadar dolu olduğunu gösterir. Hiç randevusu olmayan hekim listede çıkmaz.
    /// </summary>
    public async Task<List<HekimRaporSatiri>> HekimOzetiAsync(DateOnly baslangic, DateOnly bitis)
    {
        // Bu sorguyu query syntax ile yazdık, hizmet raporu ise method syntax ile. İkisi de aynı SQL'e çevrilir:
        //   from ... group ... by ... into g select ...   ile   .GroupBy(...).Select(g => ...) aynı şeydir.
        // "into g" ile grup g adıyla devam eder, select içinde g.Key ve g üzerinde Count/Sum kullanılır.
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
