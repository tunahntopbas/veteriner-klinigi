using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Bir kullanıcının hangi kayıtları görebileceği burada belirleniyor.
///
/// Üye adres çubuğunda id değiştirerek (/EvcilHayvan/Detay/5 yerine /EvcilHayvan/Detay/6)
/// başka bir üyenin hayvanını göremez.
///
/// Kayıt önce Id ile çekilip sonra kontrol edilmiyor, sorgunun kendisi filtreleniyor.
/// Başkasının kaydı sorgudan hiç dönmez, servis null döner ve 404 gösterilir.
/// MVC, REST API ve MCP aynı servisleri kullandığı için bu filtreler hepsinde geçerli.
/// (Bu açığın adı IDOR: Insecure Direct Object Reference.)
/// </summary>
public static class YetkiSorgulari
{
    /// <summary>
    /// Görülebilen hayvanlar:
    ///   Admin: hepsi
    ///   Veteriner: kendisinden randevu almış hayvanlar
    ///   Üye: sadece kendi hayvanları (SahipId kendi Id'si)
    /// </summary>
    public static IQueryable<EvcilHayvan> ErisilebilirHayvanlar(this IQueryable<EvcilHayvan> sorgu, KullaniciBilgisi kb)
    {
        if (kb.AdminMi)
            return sorgu;
        if (kb.VeterinerMi)
            return sorgu.Where(h => h.Randevular.Any(r => r.Veteriner!.KullaniciId == kb.Id));
        return sorgu.Where(h => h.SahipId == kb.Id);
    }

    /// <summary>
    /// Görülebilen randevular:
    ///   Admin: hepsi
    ///   Veteriner: sadece kendi randevuları
    ///   Üye: sadece kendi hayvanlarının randevuları
    /// </summary>
    public static IQueryable<Randevu> ErisilebilirRandevular(this IQueryable<Randevu> sorgu, KullaniciBilgisi kb)
    {
        if (kb.AdminMi)
            return sorgu;
        if (kb.VeterinerMi)
            return sorgu.Where(r => r.Veteriner!.KullaniciId == kb.Id);
        return sorgu.Where(r => r.EvcilHayvan!.SahipId == kb.Id);
    }
}
