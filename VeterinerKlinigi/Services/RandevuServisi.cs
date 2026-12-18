using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Randevu iş kurallarının hepsi burada.
///
/// Hayvan sahibi hayvanını, hizmeti ve hekimi seçerek randevu alır (OlusturAsync).
/// Uygunluk ve çakışma kontrolü MusaitlikServisi.RandevuUygunMuAsync içinde yapılır.
/// Hizmetin o anki süresi ve ücreti randevuya kopyalanır.
/// Randevu "Bekliyor" olarak oluşur, admin ya da ilgili veteriner onaylar veya reddeder.
/// Tamamlanan randevuya hekim muayene notu girer.
/// RandevuController (MVC), RandevularApiController (REST) ve MCP aracı randevu_olustur
/// aynı OlusturAsync metodunu çağırır.
/// </summary>
public interface IRandevuServisi
{
    Task<List<Randevu>> ListeleAsync(KullaniciBilgisi kb, RandevuDurumu? durum = null);
    Task<SayfaliListe<Randevu>> SayfaliListeleAsync(KullaniciBilgisi kb, RandevuDurumu? durum, int sayfa, int sayfaBoyutu = 10);
    Task<Randevu?> GetirAsync(int id, KullaniciBilgisi kb);
    Task<IslemSonucu<Randevu>> OlusturAsync(RandevuTalebi talep, KullaniciBilgisi kb);
    Task<IslemSonucu> GuncelleAsync(int id, RandevuTalebi talep, KullaniciBilgisi kb);
    Task<IslemSonucu> OnaylaAsync(int id, KullaniciBilgisi kb);
    Task<IslemSonucu> ReddetAsync(int id, string? neden, KullaniciBilgisi kb);
    Task<IslemSonucu> TamamlaAsync(int id, KullaniciBilgisi kb);
    Task<IslemSonucu> IptalEtAsync(int id, KullaniciBilgisi kb);
    Task<IslemSonucu> SilAsync(int id, KullaniciBilgisi kb);
    Task<IslemSonucu> MuayeneNotuKaydetAsync(int randevuId, string? teshis, string? tedavi, string notlar, KullaniciBilgisi kb);
}

/// <summary>Randevu oluşturma ve güncelleme için gereken bilgiler. MVC, API ve MCP aynı nesneyi doldurur.</summary>
public record RandevuTalebi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic, string? SahipNotu);

public class RandevuServisi : IRandevuServisi
{
    private readonly UygulamaDbContext _db;
    private readonly IMusaitlikServisi _musaitlik;

    public RandevuServisi(UygulamaDbContext db, IMusaitlikServisi musaitlik)
    {
        _db = db;
        _musaitlik = musaitlik;
    }

    // Listeleme ve detay sorgularının ortak kısmı (ilişkili tablolarla birlikte).
    private IQueryable<Randevu> DetayliSorgu() =>
        _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Include(r => r.MuayeneNotu);

    public async Task<List<Randevu>> ListeleAsync(KullaniciBilgisi kb, RandevuDurumu? durum = null) =>
        await ListeSorgusu(kb, durum).ToListAsync();

    // Admin ve üye randevu listeleri sayfalı (sayfa başına 10). REST API ve MCP bütün listeyi
    // ListeleAsync ile alır. İkisi de aynı ListeSorgusu'nu kullanır.
    public async Task<SayfaliListe<Randevu>> SayfaliListeleAsync(KullaniciBilgisi kb, RandevuDurumu? durum, int sayfa, int sayfaBoyutu = 10) =>
        await SayfaliListe<Randevu>.OlusturAsync(ListeSorgusu(kb, durum), sayfa, sayfaBoyutu);

    private IQueryable<Randevu> ListeSorgusu(KullaniciBilgisi kb, RandevuDurumu? durum) =>
        DetayliSorgu()
            .ErisilebilirRandevular(kb)                       // kullanıcıya göre filtre (başkasının randevusu gelmez)
            .Where(r => durum == null || r.Durum == durum)
            .OrderByDescending(r => r.BaslangicZamani)
            .ThenByDescending(r => r.Id)                      // aynı saatte iki randevu varsa sayfalardaki sıra değişmesin
            .AsNoTracking();

    public async Task<Randevu?> GetirAsync(int id, KullaniciBilgisi kb) =>
        await DetayliSorgu().ErisilebilirRandevular(kb).FirstOrDefaultAsync(r => r.Id == id);

    // ---------------------------------------------------------------
    // Randevu oluşturma
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<Randevu>> OlusturAsync(RandevuTalebi talep, KullaniciBilgisi kb)
    {
        // Hayvan bu kullanıcının mı? (Admin herkes adına randevu alabilir.)
        var hayvanBenim = await _db.EvcilHayvanlar
            .AnyAsync(h => h.Id == talep.EvcilHayvanId && (kb.AdminMi || h.SahipId == kb.Id));
        if (!hayvanBenim)
            // Bulunamadi durumunda REST API 404 döner. Başkasının hayvanının id'si denenirse kayıt yokmuş gibi davranılır.
            return new IslemSonucu<Randevu> { Bulunamadi = true, Hata = "Seçilen hayvan bulunamadı." };

        // Saniyeleri at: 10:30:27 değil 10:30.
        var baslangic = SaniyesizYap(talep.Baslangic);

        // Aynı anda iki kişi aynı boş saate tıklarsa ikisi de saati boş görüp kaydedebilir.
        // Bunu önlemek için şöyle yapıyoruz:
        //   transaction açılır, bu hekim için PostgreSQL kilidi alınır (pg_advisory_xact_lock),
        //   kontrol yapılır, kaydedilir ve commit edilir. Kilit commit ile kendiliğinden bırakılır.
        // Aynı hekime gelen ikinci istek birincisi bitene kadar bekler. Sonra kontrol ettiğinde
        // saatin dolu olduğunu görür ve "çakışıyor" cevabı alır.
        return await _db.YenidenDenenebilirAsync(async () =>
        {
            await using var islem = await _db.Database.BeginTransactionAsync();
            await KilitleriAlAsync(talep.VeterinerId, talep.EvcilHayvanId);

            // Uygun değilse nedeni kullanıcıya döner.
            var uygunluk = await _musaitlik.RandevuUygunMuAsync(
                talep.VeterinerId, talep.HizmetId, baslangic, talep.EvcilHayvanId);
            if (!uygunluk.Basarili)
                return IslemSonucu<Randevu>.Basarisiz(uygunluk.Hata!);

            var hizmet = await _db.Hizmetler.FirstAsync(h => h.Id == talep.HizmetId);

            var randevu = new Randevu
            {
                EvcilHayvanId = talep.EvcilHayvanId,
                HizmetId = talep.HizmetId,
                VeterinerId = talep.VeterinerId,
                BaslangicZamani = baslangic,
                BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
                SureDakika = hizmet.SureDakika,     // hizmetin o anki süresi kopyalanır
                Ucret = hizmet.Ucret,               // hizmetin o anki ücreti kopyalanır
                Durum = RandevuDurumu.Bekliyor,     // her randevu "Bekliyor" ile başlar
                SahipNotu = string.IsNullOrWhiteSpace(talep.SahipNotu) ? null : talep.SahipNotu.Trim(),
                OlusturmaZamani = DateTime.Now
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();
            await islem.CommitAsync();

            return IslemSonucu<Randevu>.Tamam(randevu);
        });
    }

    // Sahip, henüz onaylanmamış randevusunun saatini, hekimini ya da hizmetini değiştirebilir.
    public async Task<IslemSonucu> GuncelleAsync(int id, RandevuTalebi talep, KullaniciBilgisi kb)
    {
        return await _db.YenidenDenenebilirAsync(async () =>
        {
            var randevu = await _db.Randevular
                .Where(r => kb.AdminMi || r.EvcilHayvan!.SahipId == kb.Id)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (randevu is null)
                return IslemSonucu.KayitYok();
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return IslemSonucu.Basarisiz("Sadece 'Bekliyor' durumundaki randevular değiştirilebilir.");

            var hayvanBenim = await _db.EvcilHayvanlar
                .AnyAsync(h => h.Id == talep.EvcilHayvanId && (kb.AdminMi || h.SahipId == kb.Id));
            if (!hayvanBenim)
                return IslemSonucu.Basarisiz("Seçilen hayvan bulunamadı.");

            var baslangic = SaniyesizYap(talep.Baslangic);

            await using var islem = await _db.Database.BeginTransactionAsync();
            await KilitleriAlAsync(talep.VeterinerId, talep.EvcilHayvanId);

            // Randevu kendisiyle çakışmasın diye haricRandevuId = id
            var uygunluk = await _musaitlik.RandevuUygunMuAsync(
                talep.VeterinerId, talep.HizmetId, baslangic, talep.EvcilHayvanId, haricRandevuId: id);
            if (!uygunluk.Basarili)
                return uygunluk;

            var hizmet = await _db.Hizmetler.FirstAsync(h => h.Id == talep.HizmetId);
            randevu.EvcilHayvanId = talep.EvcilHayvanId;
            randevu.HizmetId = talep.HizmetId;
            randevu.VeterinerId = talep.VeterinerId;
            randevu.BaslangicZamani = baslangic;
            randevu.BitisZamani = baslangic.AddMinutes(hizmet.SureDakika);
            randevu.SureDakika = hizmet.SureDakika;
            randevu.Ucret = hizmet.Ucret;
            randevu.SahipNotu = string.IsNullOrWhiteSpace(talep.SahipNotu) ? null : talep.SahipNotu.Trim();

            await _db.SaveChangesAsync();
            await islem.CommitAsync();
            return IslemSonucu.Tamam();
        });
    }

    // ---------------------------------------------------------------
    // Onay mekanizması (durum geçişleri)
    // ---------------------------------------------------------------

    public Task<IslemSonucu> OnaylaAsync(int id, KullaniciBilgisi kb) =>
        DurumDegistirAsync(id, RandevuDurumu.Onaylandi, kb, null);

    public Task<IslemSonucu> ReddetAsync(int id, string? neden, KullaniciBilgisi kb) =>
        DurumDegistirAsync(id, RandevuDurumu.Reddedildi, kb, neden);

    public Task<IslemSonucu> TamamlaAsync(int id, KullaniciBilgisi kb) =>
        DurumDegistirAsync(id, RandevuDurumu.Tamamlandi, kb, null);

    /// <summary>
    /// Onaylama, reddetme ve tamamlama: sadece admin ya da randevunun kendi hekimi yapabilir.
    /// Başka hekimin randevusu sorgudan hiç dönmez, "bulunamadı" cevabı verilir.
    /// </summary>
    private async Task<IslemSonucu> DurumDegistirAsync(int id, RandevuDurumu yeniDurum, KullaniciBilgisi kb, string? redNedeni)
    {
        if (!kb.AdminMi && !kb.VeterinerMi)
            return IslemSonucu.KayitYok();

        var randevu = await _db.Randevular
            .Where(r => kb.AdminMi || r.Veteriner!.KullaniciId == kb.Id)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return IslemSonucu.KayitYok();

        if (!GecisGecerliMi(randevu.Durum, yeniDurum))
            return IslemSonucu.Basarisiz(
                $"'{DurumAdi(randevu.Durum)}' durumundaki randevu '{DurumAdi(yeniDurum)}' yapılamaz.");

        // Muayene notu tamamlanan randevuya girilir. Saati gelmemiş randevu tamamlanamaz,
        // yoksa yarınki randevuya bugünden not yazılır ve ciroya girerdi.
        // "Şimdi" sunucunun yerel saatidir (klinik saati, Europe/Istanbul).
        var simdi = DateTime.Now;
        if (yeniDurum == RandevuDurumu.Tamamlandi && randevu.BaslangicZamani > simdi)
            return IslemSonucu.Basarisiz("Henüz saati gelmemiş randevu tamamlanamaz.");

        // Saati geçmiş bir talep artık onaylanamaz, sadece reddedilebilir.
        if (yeniDurum == RandevuDurumu.Onaylandi && randevu.BaslangicZamani <= simdi)
            return IslemSonucu.Basarisiz("Saati geçmiş randevu onaylanamaz; reddedebilirsiniz.");

        // Red nedeni zorunlu, sahip randevusunun neden reddedildiğini detay sayfasında görür.
        if (yeniDurum == RandevuDurumu.Reddedildi)
        {
            if (string.IsNullOrWhiteSpace(redNedeni))
                return IslemSonucu.Basarisiz("Reddetmek için bir neden yazın; neden hayvan sahibine gösterilir.");
            if (redNedeni.Trim().Length > 300)
                return IslemSonucu.Basarisiz("Red nedeni en fazla 300 karakter olabilir.");
            randevu.RedNedeni = redNedeni.Trim();
        }

        randevu.Durum = yeniDurum;

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Sahip kendi randevusunu, admin herhangi bir randevuyu iptal edebilir.
    public async Task<IslemSonucu> IptalEtAsync(int id, KullaniciBilgisi kb)
    {
        var randevu = await _db.Randevular
            .Where(r => kb.AdminMi || r.EvcilHayvan!.SahipId == kb.Id)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return IslemSonucu.KayitYok();

        if (!GecisGecerliMi(randevu.Durum, RandevuDurumu.IptalEdildi))
            return IslemSonucu.Basarisiz($"'{DurumAdi(randevu.Durum)}' durumundaki randevu iptal edilemez.");
        if (!kb.AdminMi && randevu.BaslangicZamani <= DateTime.Now)
            return IslemSonucu.Basarisiz("Saati geçmiş randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Kalıcı silme sadece admin için. Sahip ise iptal eder, kayıt geçmişte kalır.
    public async Task<IslemSonucu> SilAsync(int id, KullaniciBilgisi kb)
    {
        if (!kb.AdminMi)
            return IslemSonucu.KayitYok();
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu is null)
            return IslemSonucu.KayitYok();
        // Tamamlanmış randevu hayvanın muayene geçmişidir ve ciroya girer. Silinirse muayene notu da
        // birlikte silinir ve geçmiş raporlar değişir. Hayvan silme kuralıyla aynı mantık.
        if (randevu.Durum == RandevuDurumu.Tamamlandi)
            return IslemSonucu.Basarisiz("Tamamlanmış randevu muayene geçmişinin parçasıdır; kalıcı olarak silinemez.");
        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // ---------------------------------------------------------------
    // Muayene notu
    // ---------------------------------------------------------------
    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(int randevuId, string? teshis, string? tedavi,
        string notlar, KullaniciBilgisi kb)
    {
        // Notu sadece randevunun kendi hekimi yazabilir (admin bile hekim adına yazamaz).
        var randevu = await _db.Randevular
            .Include(r => r.MuayeneNotu)
            .Where(r => r.Veteriner!.KullaniciId == kb.Id)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null)
            return IslemSonucu.KayitYok();
        if (randevu.Durum != RandevuDurumu.Tamamlandi)
            return IslemSonucu.Basarisiz("Muayene notu sadece 'Tamamlandı' durumundaki randevuya yazılabilir.");

        // Not varsa güncelle, yoksa oluştur.
        randevu.MuayeneNotu ??= new MuayeneNotu { RandevuId = randevu.Id };
        randevu.MuayeneNotu.Teshis = teshis;
        randevu.MuayeneNotu.Tedavi = tedavi;
        randevu.MuayeneNotu.Notlar = notlar;
        randevu.MuayeneNotu.YazilmaZamani = DateTime.Now;

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // ---------------------------------------------------------------
    // Yardımcılar
    // ---------------------------------------------------------------

    /// <summary>
    /// Transaction içinde iki PostgreSQL "advisory" kilidi alır, transaction bitince kilitler kendiliğinden bırakılır:
    ///   (0, veterinerId): aynı hekime aynı anda gelen iki randevu sırayla işlenir (hekim çakışması).
    ///   (1, evcilHayvanId): aynı hayvana farklı hekimlerden aynı anda gelen iki randevu da sırayla işlenir
    ///                       (hayvan aynı anda iki yerde olamaz).
    /// İki sayılı kilit kullanıyoruz ki "hekim 3" ile "hayvan 3" aynı kilit sayılmasın.
    /// İlk sayı kilidin türü, ikinci sayı kaydın id'si.
    /// Kilitler hep aynı sırayla (önce hekim, sonra hayvan) alındığı için kilitlenme (deadlock) olmaz.
    /// </summary>
    private async Task KilitleriAlAsync(int veterinerId, int evcilHayvanId)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(0, {veterinerId})");
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(1, {evcilHayvanId})");
    }

    // ---------------------------------------------------------------

    /// <summary>Hangi durumdan hangi duruma geçilebileceği (Models/RandevuDurumu.cs).</summary>
    public static bool GecisGecerliMi(RandevuDurumu mevcut, RandevuDurumu yeni) => (mevcut, yeni) switch
    {
        (RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi) => true,
        (RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi) => true,
        (RandevuDurumu.Bekliyor, RandevuDurumu.IptalEdildi) => true,
        (RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi) => true,
        (RandevuDurumu.Onaylandi, RandevuDurumu.IptalEdildi) => true,
        _ => false
    };

    public static string DurumAdi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => "İptal Edildi"
    };

    private static DateTime SaniyesizYap(DateTime t) =>
        new(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0, DateTimeKind.Unspecified);
}
