using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Evcil hayvan ekleme, listeleme, güncelleme ve silme.
/// Bir üye birden fazla hayvan kaydedebilir (tür, ırk, doğum tarihi, kilo).
/// Her metot KullaniciBilgisi alır ve sorgular YetkiSorgulari.ErisilebilirHayvanlar ile filtrelenir.
/// Başkasının hayvanı sorgudan hiç dönmez, controller bu durumda 404 gösterir.
/// </summary>
public interface IEvcilHayvanServisi
{
    Task<List<EvcilHayvan>> ListeleAsync(KullaniciBilgisi kb);
    Task<EvcilHayvan?> GetirAsync(int id, KullaniciBilgisi kb);
    Task<List<EvcilHayvan>> AdIleBulAsync(string ad, KullaniciBilgisi kb);
    Task<IslemSonucu<EvcilHayvan>> EkleAsync(EvcilHayvan hayvan, KullaniciBilgisi kb);
    Task<IslemSonucu> GuncelleAsync(int id, EvcilHayvan bilgiler, KullaniciBilgisi kb);
    Task<IslemSonucu> SilAsync(int id, KullaniciBilgisi kb);
}

public class EvcilHayvanServisi : IEvcilHayvanServisi
{
    private readonly UygulamaDbContext _db;

    public EvcilHayvanServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<List<EvcilHayvan>> ListeleAsync(KullaniciBilgisi kb) =>
        await _db.EvcilHayvanlar
            .ErisilebilirHayvanlar(kb)        // kullanıcıya göre filtre
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)     // kartta sıradaki aşıyı göstermek için
            .OrderBy(h => h.Ad)
            .AsNoTracking()
            .ToListAsync();

    public async Task<EvcilHayvan?> GetirAsync(int id, KullaniciBilgisi kb) =>
        await _db.EvcilHayvanlar
            .ErisilebilirHayvanlar(kb)        // başkasının hayvanıysa sorgu boş döner
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
            .Include(h => h.Randevular.OrderByDescending(r => r.BaslangicZamani)).ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
            .AsSplitQuery()
            .FirstOrDefaultAsync(h => h.Id == id);

    // MCP aracı asi_takvimi("Lokum") için isimle arama. Yine sadece kullanıcının erişebildiği hayvanlar arasında arar.
    public async Task<List<EvcilHayvan>> AdIleBulAsync(string ad, KullaniciBilgisi kb) =>
        await _db.EvcilHayvanlar
            .ErisilebilirHayvanlar(kb)
            .Where(h => h.Ad.ToLower() == ad.Trim().ToLower())
            .AsNoTracking()
            .ToListAsync();

    public async Task<IslemSonucu<EvcilHayvan>> EkleAsync(EvcilHayvan hayvan, KullaniciBilgisi kb)
    {
        var tarihHatasi = DogumTarihiKontrol(hayvan.DogumTarihi);
        if (tarihHatasi is not null)
            return IslemSonucu<EvcilHayvan>.Basarisiz(tarihHatasi);

        // Sahip formdan alınmaz, giriş yapan kullanıcıdır.
        hayvan.SahipId = kb.Id;
        hayvan.KayitZamani = DateTime.Now;

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        return IslemSonucu<EvcilHayvan>.Tamam(hayvan);
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, EvcilHayvan bilgiler, KullaniciBilgisi kb)
    {
        // Sadece sahibi ya da admin düzenleyebilir. Veteriner görebilir ama düzenleyemez.
        var hayvan = await _db.EvcilHayvanlar
            .Where(h => kb.AdminMi || h.SahipId == kb.Id)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return IslemSonucu.KayitYok();

        var tarihHatasi = DogumTarihiKontrol(bilgiler.DogumTarihi);
        if (tarihHatasi is not null)
            return IslemSonucu.Basarisiz(tarihHatasi);

        // Aşı doğum tarihinden önce yapılmış olamaz (AsiServisi.TarihKontrol). Bu yüzden doğum tarihi en eski aşıdan sonraya alınamaz.
        var ilkAsi = await _db.AsiKayitlari.Where(a => a.EvcilHayvanId == id)
            .MinAsync(a => (DateOnly?)a.YapildigiTarih);
        if (ilkAsi is not null && bilgiler.DogumTarihi > ilkAsi)
            return IslemSonucu.Basarisiz($"Hayvanın {ilkAsi:dd.MM.yyyy} tarihli aşı kaydı var; doğum tarihi bundan sonra olamaz.");

        hayvan.Ad = bilgiler.Ad;
        hayvan.Tur = bilgiler.Tur;
        hayvan.Irk = bilgiler.Irk;
        hayvan.DogumTarihi = bilgiler.DogumTarihi;
        hayvan.Kilo = bilgiler.Kilo;

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id, KullaniciBilgisi kb)
    {
        var hayvan = await _db.EvcilHayvanlar
            .Where(h => kb.AdminMi || h.SahipId == kb.Id)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return IslemSonucu.KayitYok();

        var aktifRandevuVar = await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id &&
            (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));
        if (aktifRandevuVar)
            return IslemSonucu.Basarisiz("Bu hayvanın bekleyen veya onaylı randevusu var. Önce randevuyu iptal edin.");

        // Hekim ve hizmet silmede olduğu gibi geçmiş muayeneler (muayene notu, ciro raporu) kaybolmasın.
        // Tamamlanmış randevusu olan hayvan silinmez.
        var muayeneGecmisiVar = await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id && r.Durum == RandevuDurumu.Tamamlandi);
        if (muayeneGecmisiVar)
            return IslemSonucu.Basarisiz("Bu hayvanın muayene geçmişi (tamamlanmış randevusu) var. Klinik kayıtları ve raporlar bozulmasın diye silinemez.");

        // Aşı kayıtları ve reddedilmiş ya da iptal edilmiş randevular da birlikte silinir (DbContext'teki cascade ayarı).
        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    private static string? DogumTarihiKontrol(DateOnly tarih)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (tarih > bugun) return "Doğum tarihi gelecekte olamaz.";
        if (tarih < bugun.AddYears(-50)) return "Doğum tarihi çok eski görünüyor.";
        return null;
    }
}
