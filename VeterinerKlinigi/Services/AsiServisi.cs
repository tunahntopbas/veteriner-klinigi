using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Aşı kayıtları.
/// ÖDEV 3.3 — Aşı adı, yapıldığı tarih, bir sonraki doz tarihi.
/// ÖDEV Beklenen-CRUD — Aşı Kaydı için tam CRUD.
///
/// AsiTakvimiAsync: hem REST API (GET /api/evcil-hayvanlar/{id}/asilar)
/// hem MCP aracı (asi_takvimi) bu TEK metodu çağırır (ÖDEV 6.3).
///
/// Yetki: Aşı kaydını hayvanın sahibi, o hayvana bakan hekim ve Admin ekleyebilir.
/// Düzenleme/silme: hekim ve Admin erişebildikleri bütün kayıtları; üye yalnızca KENDİ eklediği kayıtları
/// (EkleyenKullaniciId). Hekimin/kliniğin girdiği kayıtlar üye için salt okunurdur; adresten zorlanırsa 404.
/// </summary>
public interface IAsiServisi
{
    Task<AsiKaydi?> GetirAsync(int id, KullaniciBilgisi kb);
    Task<AsiKaydi?> YonetilebilirGetirAsync(int id, KullaniciBilgisi kb);
    Task<AsiTakvimi?> AsiTakvimiAsync(int evcilHayvanId, KullaniciBilgisi kb);
    Task<IslemSonucu<AsiKaydi>> EkleAsync(AsiKaydi asi, KullaniciBilgisi kb);
    Task<IslemSonucu> GuncelleAsync(int id, AsiKaydi bilgiler, KullaniciBilgisi kb);
    Task<IslemSonucu> SilAsync(int id, KullaniciBilgisi kb);
}

/// <summary>Bir hayvanın aşı durumu: yapılmış aşılar + yaklaşan dozlar.</summary>
public record AsiTakvimi(EvcilHayvan Hayvan, List<AsiKaydi> Gecmis, List<AsiKaydi> Yaklasan);

public class AsiServisi : IAsiServisi
{
    private readonly UygulamaDbContext _db;

    public AsiServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<AsiKaydi?> GetirAsync(int id, KullaniciBilgisi kb) =>
        await _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            // Aşının hayvanı kullanıcının erişebildiği hayvanlardan biri mi?
            .Where(a => _db.EvcilHayvanlar.ErisilebilirHayvanlar(kb).Any(h => h.Id == a.EvcilHayvanId))
            .FirstOrDefaultAsync(a => a.Id == id);

    /// <summary>Admin ve hekim her kaydı, üye yalnızca kendi eklediği kaydı yönetir (eski kayıtlarda ekleyen boş = klinik kaydı).</summary>
    public static bool YonetebilirMi(AsiKaydi asi, KullaniciBilgisi kb) =>
        kb.AdminMi || kb.VeterinerMi || (asi.EkleyenKullaniciId is not null && asi.EkleyenKullaniciId == kb.Id);

    /// <summary>Düzenlenecek/silinecek kayıt: görülebilir VE bu kullanıcı yönetebilir; değilse null (→ 404).</summary>
    public async Task<AsiKaydi?> YonetilebilirGetirAsync(int id, KullaniciBilgisi kb)
    {
        var asi = await GetirAsync(id, kb);
        return asi is not null && YonetebilirMi(asi, kb) ? asi : null;
    }

    /// <summary>
    /// Bir hayvanın henüz yapılmamış sonraki dozları, tarihe göre sıralı.
    /// Sonraki doz tarihi GEÇMİŞ olsa da listede kalır (gecikmiş aşı), ancak aynı aşı o kayıttan sonra
    /// yeniden yapılmışsa (daha yeni bir kayıt varsa) eski kaydın "sonraki dozu" artık beklenmez.
    /// Örnek: Kuduz 01.11.2025 yapıldı, sonraki 01.11.2026 → 01.11.2026 geçtiyse ve yeni kuduz kaydı yoksa gecikmiş.
    /// Ana sayfa özeti, hayvan kartı, REST API ve MCP aynı kuralı buradan kullanır.
    /// </summary>
    public static IEnumerable<AsiKaydi> BekleyenDozlar(IEnumerable<AsiKaydi> asilar)
    {
        var liste = asilar.ToList();
        return liste
            .Where(a => a.SonrakiDozTarihi != null
                        && !liste.Any(b => b.AsiAdi == a.AsiAdi && b.YapildigiTarih > a.YapildigiTarih))
            .OrderBy(a => a.SonrakiDozTarihi);
    }

    public async Task<AsiTakvimi?> AsiTakvimiAsync(int evcilHayvanId, KullaniciBilgisi kb)
    {
        var hayvan = await _db.EvcilHayvanlar.ErisilebilirHayvanlar(kb)
            .AsNoTracking().FirstOrDefaultAsync(h => h.Id == evcilHayvanId);
        if (hayvan is null)
            return null;

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        // ÖDEV 5.2 — LINQ ile filtreleme: geçmiş = yapılmış tüm aşılar (yeniden eskiye),
        // yaklaşan = henüz yapılmamış sonraki dozlar (yakından uzağa). Tarihi geçmiş ama yapılmamış doz
        // da burada kalır (gecikmiş; kalanGun eksi çıkar). Bkz. BekleyenDozlar.
        var asilar = await _db.AsiKayitlari
            .Where(a => a.EvcilHayvanId == evcilHayvanId)
            .AsNoTracking()
            .ToListAsync();

        var gecmis = asilar.OrderByDescending(a => a.YapildigiTarih).ToList();
        var yaklasan = BekleyenDozlar(asilar).ToList();

        return new AsiTakvimi(hayvan, gecmis, yaklasan);
    }

    public async Task<IslemSonucu<AsiKaydi>> EkleAsync(AsiKaydi asi, KullaniciBilgisi kb)
    {
        var dogumTarihi = await _db.EvcilHayvanlar.ErisilebilirHayvanlar(kb)
            .Where(h => h.Id == asi.EvcilHayvanId)
            .Select(h => (DateOnly?)h.DogumTarihi)
            .FirstOrDefaultAsync();
        if (dogumTarihi is null)
            return IslemSonucu<AsiKaydi>.KayitYok();

        var hata = TarihKontrol(asi, dogumTarihi.Value);
        if (hata is not null)
            return IslemSonucu<AsiKaydi>.Basarisiz(hata);

        asi.EkleyenKullaniciId = kb.Id;     // formdan gelmez; her zaman giriş yapan kullanıcı
        _db.AsiKayitlari.Add(asi);
        await _db.SaveChangesAsync();
        return IslemSonucu<AsiKaydi>.Tamam(asi);
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, AsiKaydi bilgiler, KullaniciBilgisi kb)
    {
        var asi = await YonetilebilirGetirAsync(id, kb);
        if (asi is null)
            return IslemSonucu.KayitYok();

        var hata = TarihKontrol(bilgiler, asi.EvcilHayvan!.DogumTarihi);
        if (hata is not null)
            return IslemSonucu.Basarisiz(hata);

        asi.AsiAdi = bilgiler.AsiAdi;
        asi.YapildigiTarih = bilgiler.YapildigiTarih;
        asi.SonrakiDozTarihi = bilgiler.SonrakiDozTarihi;
        asi.Notlar = bilgiler.Notlar;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id, KullaniciBilgisi kb)
    {
        var asi = await YonetilebilirGetirAsync(id, kb);
        if (asi is null)
            return IslemSonucu.KayitYok();
        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    private static string? TarihKontrol(AsiKaydi asi, DateOnly dogumTarihi)
    {
        if (asi.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
            return "Aşının yapıldığı tarih gelecekte olamaz.";
        if (asi.YapildigiTarih < dogumTarihi)
            return $"Aşının yapıldığı tarih hayvanın doğum tarihinden ({dogumTarihi:dd.MM.yyyy}) önce olamaz.";
        if (asi.SonrakiDozTarihi is not null && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            return "Sonraki doz tarihi, yapıldığı tarihten sonra olmalı.";
        return null;
    }
}
