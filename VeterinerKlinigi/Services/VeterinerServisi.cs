using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Hekim yönetimi.
/// ÖDEV 2.1 — Hekim tanımlama (giriş hesabıyla birlikte).
/// ÖDEV 2.2 — Uzmanlık alanları ve verebildiği hizmetler.
/// ÖDEV 2.3 — Müsaitlik aralıkları ekleme/silme.
/// ÖDEV Beklenen-CRUD — Veteriner için tam CRUD.
/// </summary>
public interface IVeterinerServisi
{
    Task<List<Veteriner>> ListeleAsync(bool sadeceAktifler);
    Task<Veteriner?> GetirAsync(int id);
    Task<Veteriner?> KullaniciIleGetirAsync(string kullaniciId);
    Task<IslemSonucu<Veteriner>> EkleAsync(Veteriner veteriner, string eposta, string sifre, int[] uzmanlikIdleri, int[] hizmetIdleri);
    Task<IslemSonucu> GuncelleAsync(int id, Veteriner bilgiler, int[] uzmanlikIdleri, int[] hizmetIdleri);
    Task<IslemSonucu> SilAsync(int id);
    Task<IslemSonucu> MusaitlikEkleAsync(int veterinerId, DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis);
    Task<IslemSonucu> MusaitlikSilAsync(int veterinerId, int musaitlikId);
}

public class VeterinerServisi : IVeterinerServisi
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public VeterinerServisi(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    public async Task<List<Veteriner>> ListeleAsync(bool sadeceAktifler) =>
        await _db.Veterinerler
            .Where(v => !sadeceAktifler || v.Aktif)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .OrderBy(v => v.AdSoyad)
            .AsSplitQuery()          // birden fazla Include → tek dev JOIN yerine ayrı sorgular
            .AsNoTracking()
            .ToListAsync();

    public async Task<Veteriner?> GetirAsync(int id) =>
        await _db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .Include(v => v.Kullanici)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

    public async Task<Veteriner?> KullaniciIleGetirAsync(string kullaniciId) =>
        await _db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);

    public Task<IslemSonucu<Veteriner>> EkleAsync(Veteriner veteriner, string eposta, string sifre,
        int[] uzmanlikIdleri, int[] hizmetIdleri) =>
        // Bağlantı koparsa hepsi baştan denenir (Data/YenidenDeneme.cs).
        _db.YenidenDenenebilirAsync(async () =>
        {
            if (veteriner.Aktif && hizmetIdleri.Length == 0)
                return IslemSonucu<Veteriner>.Basarisiz(HizmetsizAktifHekimHatasi);

            // Hekim de giriş yapacağı için önce bir kullanıcı hesabı (AspNetUsers) oluşturulur.
            var kullanici = new Kullanici { UserName = eposta, Email = eposta, EmailConfirmed = true, AdSoyad = veteriner.AdSoyad };

            // DİKKAT: Hesap + rol + hekim kaydı ya HEP BİRLİKTE olmalı ya HİÇ (transaction).
            // Aksi hâlde hesap oluşup hekim kaydı hata verirse sahipsiz bir kullanıcı kalır.
            await using var islem = await _db.Database.BeginTransactionAsync();

            var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                return IslemSonucu<Veteriner>.Basarisiz(string.Join(" ", sonuc.Errors.Select(e => e.Description)));
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Veteriner);

            veteriner.KullaniciId = kullanici.Id;
            veteriner.KlinikId = await _db.Klinikler.OrderBy(k => k.Id).Select(k => k.Id).FirstAsync();
            veteriner.Uzmanliklar = await _db.Uzmanliklar.Where(u => uzmanlikIdleri.Contains(u.Id)).ToListAsync();
            veteriner.Hizmetler = await _db.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync();

            _db.Veterinerler.Add(veteriner);
            await _db.SaveChangesAsync();
            await islem.CommitAsync();

            return IslemSonucu<Veteriner>.Tamam(veteriner);
        });

    // Hizmeti olmayan hekim uygun hekim listesine hiç giremez; aktif görünüp randevu alamaz.
    private const string HizmetsizAktifHekimHatasi =
        "Aktif bir hekim en az bir hizmet verebilmeli; hizmeti olmayan hekim randevu listelerinde görünmez.";

    public async Task<IslemSonucu> GuncelleAsync(int id, Veteriner bilgiler, int[] uzmanlikIdleri, int[] hizmetIdleri)
    {
        var veteriner = await GetirAsync(id);
        if (veteriner is null)
            return IslemSonucu.KayitYok();
        if (bilgiler.Aktif && hizmetIdleri.Length == 0)
            return IslemSonucu.Basarisiz(HizmetsizAktifHekimHatasi);

        // Pasif hekim yeni randevu alamaz ve uygun hekim listesinde görünmez. İleri tarihli bekleyen/onaylı
        // randevuları varken pasif yapılırsa o randevular sahipsiz kalır: önce iptal edilmeli ya da reddedilmeli.
        if (veteriner.Aktif && !bilgiler.Aktif)
        {
            var simdi = DateTime.Now;
            var ileriRandevu = await _db.Randevular.CountAsync(r => r.VeterinerId == id
                && r.BaslangicZamani > simdi
                && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));
            if (ileriRandevu > 0)
                return IslemSonucu.Basarisiz(
                    $"{veteriner.AdSoyad} hekiminin ileri tarihli {ileriRandevu} bekleyen/onaylı randevusu var. " +
                    "Pasif yapmadan önce bu randevuları iptal edin veya reddedin.");
        }

        // Hekimden çıkarılan bir hizmet için ileri tarihli bekleyen/onaylı randevu varsa o randevular
        // "bu hekim bu hizmeti vermiyor" durumuna düşer. Önce o randevular iptal edilmeli ya da reddedilmeli.
        var cikarilanlar = veteriner.Hizmetler.Where(h => !hizmetIdleri.Contains(h.Id)).ToList();
        if (cikarilanlar.Count > 0)
        {
            var simdi = DateTime.Now;
            var cikarilanIdler = cikarilanlar.Select(h => h.Id).ToList();
            var etkilenen = await _db.Randevular.CountAsync(r => r.VeterinerId == id
                && cikarilanIdler.Contains(r.HizmetId)
                && r.BaslangicZamani > simdi
                && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));
            if (etkilenen > 0)
                return IslemSonucu.Basarisiz(
                    $"Çıkarılan hizmet(ler) için ({string.Join(", ", cikarilanlar.Select(h => h.Ad))}) ileri tarihli " +
                    $"{etkilenen} bekleyen/onaylı randevu var. Hizmeti çıkarmadan önce bu randevuları iptal edin veya reddedin.");
        }

        veteriner.AdSoyad = bilgiler.AdSoyad;
        veteriner.Unvan = bilgiler.Unvan;
        veteriner.Telefon = bilgiler.Telefon;
        veteriner.Aktif = bilgiler.Aktif;
        if (veteriner.Kullanici is not null)
            veteriner.Kullanici.AdSoyad = bilgiler.AdSoyad;

        // Çok ↔ çok: listeyi baştan kuruyoruz; EF ara tabloya ekleme/silme SQL'lerini kendisi üretir.
        veteriner.Uzmanliklar.Clear();
        veteriner.Uzmanliklar.AddRange(await _db.Uzmanliklar.Where(u => uzmanlikIdleri.Contains(u.Id)).ToListAsync());
        veteriner.Hizmetler.Clear();
        veteriner.Hizmetler.AddRange(await _db.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync());

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public Task<IslemSonucu> SilAsync(int id) =>
        _db.YenidenDenenebilirAsync(async () =>
        {
            var veteriner = await _db.Veterinerler.FindAsync(id);
            if (veteriner is null)
                return IslemSonucu.KayitYok();

            if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
                return IslemSonucu.Basarisiz("Bu hekimin randevu geçmişi var; silmek yerine 'Pasif' yapın.");

            // Hekim kaydı ve giriş hesabı birlikte silinir; biri başarısız olursa ikisi de kalır.
            await using var islem = await _db.Database.BeginTransactionAsync();
            var kullanici = await _kullaniciYoneticisi.FindByIdAsync(veteriner.KullaniciId);
            _db.Veterinerler.Remove(veteriner);
            await _db.SaveChangesAsync();
            if (kullanici is not null)
            {
                var sonuc = await _kullaniciYoneticisi.DeleteAsync(kullanici); // giriş hesabı da silinir
                if (!sonuc.Succeeded)
                    return IslemSonucu.Basarisiz("Hekimin giriş hesabı silinemedi; hiçbir şey değiştirilmedi.");
            }
            await islem.CommitAsync();
            return IslemSonucu.Tamam();
        });

    // ÖDEV 2.3 — Müsaitlik aralığı ekleme
    public async Task<IslemSonucu> MusaitlikEkleAsync(int veterinerId, DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis)
    {
        if (baslangic >= bitis)
            return IslemSonucu.Basarisiz("Başlangıç saati bitişten önce olmalı.");
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == veterinerId))
            return IslemSonucu.KayitYok();

        // Klinik o saatlerde hiç açık değilse aralık kaydedilir ama hiçbir zaman randevu alınamaz.
        // Kısmen taşan aralık sorun değil: boş saatler klinik saatleriyle kesişimden üretiliyor (MusaitlikServisi).
        var calisma = await _db.CalismaSaatleri.AsNoTracking().FirstOrDefaultAsync(c => c.Gun == gun);
        if (calisma is null || calisma.Kapali)
            return IslemSonucu.Basarisiz($"Klinik {GunAdlari.Ad(gun)} günleri kapalı; bu güne müsaitlik eklenemez.");
        if (baslangic >= calisma.KapanisSaati || calisma.AcilisSaati >= bitis)
            return IslemSonucu.Basarisiz(
                $"Klinik {GunAdlari.Ad(gun)} günü {calisma.AcilisSaati:HH\\:mm}–{calisma.KapanisSaati:HH\\:mm} arası açık; " +
                $"{baslangic:HH\\:mm}–{bitis:HH\\:mm} aralığında randevu alınamaz.");

        // Aynı gün kendi başka aralığıyla çakışmasın (aralık çakışma formülü: aBas < bBit && bBas < aBit).
        var cakisiyor = await _db.VeterinerMusaitlikleri.AnyAsync(m =>
            m.VeterinerId == veterinerId && m.Gun == gun &&
            baslangic < m.BitisSaati && m.BaslangicSaati < bitis);
        if (cakisiyor)
            return IslemSonucu.Basarisiz("Bu aralık hekimin aynı gündeki başka bir müsaitlik aralığıyla çakışıyor.");

        _db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
        {
            VeterinerId = veterinerId, Gun = gun, BaslangicSaati = baslangic, BitisSaati = bitis
        });
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MusaitlikSilAsync(int veterinerId, int musaitlikId)
    {
        var musaitlik = await _db.VeterinerMusaitlikleri
            .FirstOrDefaultAsync(m => m.Id == musaitlikId && m.VeterinerId == veterinerId);
        if (musaitlik is null)
            return IslemSonucu.KayitYok();

        // Aralık silinirse içine düşen ileri tarihli randevular "hekimin çalışmadığı saate" kalır.
        // Haftanın günü ve saat aralığı kontrolü bellekte yapılır (hekimin ileri randevuları az sayıda).
        var simdi = DateTime.Now;
        var ileriRandevular = await _db.Randevular
            .Where(r => r.VeterinerId == veterinerId && r.BaslangicZamani > simdi
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .Select(r => r.BaslangicZamani)
            .ToListAsync();
        var icindekiler = ileriRandevular.Count(t => t.DayOfWeek == musaitlik.Gun
            && TimeOnly.FromDateTime(t) >= musaitlik.BaslangicSaati && TimeOnly.FromDateTime(t) < musaitlik.BitisSaati);
        if (icindekiler > 0)
            return IslemSonucu.Basarisiz(
                $"{GunAdlari.Ad(musaitlik.Gun)} {musaitlik.BaslangicSaati:HH\\:mm}–{musaitlik.BitisSaati:HH\\:mm} aralığında ileri tarihli " +
                $"{icindekiler} bekleyen/onaylı randevu var. Aralığı silmeden önce bu randevuları iptal edin veya reddedin.");

        _db.VeterinerMusaitlikleri.Remove(musaitlik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }
}
