using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Sayfalara bölünmüş liste: o sayfadaki kayıtlar ve sayfa bilgisi.
/// Randevu listeleri uzadıkça hepsini tek seferde çekmek yerine veritabanından
/// sadece istenen sayfa alınır (Skip/Take, SQL'de OFFSET/LIMIT).
/// </summary>
public class SayfaliListe<T>
{
    public List<T> Ogeler { get; }
    public int Sayfa { get; }          // 1'den başlar
    public int SayfaBoyutu { get; }
    public int ToplamKayit { get; }
    public int ToplamSayfa => Math.Max(1, (int)Math.Ceiling(ToplamKayit / (double)SayfaBoyutu));
    public bool OncekiVar => Sayfa > 1;
    public bool SonrakiVar => Sayfa < ToplamSayfa;

    public SayfaliListe(List<T> ogeler, int sayfa, int sayfaBoyutu, int toplamKayit)
    {
        Ogeler = ogeler;
        Sayfa = sayfa;
        SayfaBoyutu = sayfaBoyutu;
        ToplamKayit = toplamKayit;
    }

    /// <summary>
    /// Sorgudan istenen sayfayı çeker. Önce toplam kayıt sayılır (COUNT), sonra sadece o sayfa okunur.
    /// Adres çubuğuna ?sayfa=999 yazılırsa son sayfa, ?sayfa=-3 yazılırsa ilk sayfa gösterilir.
    /// Sorgu sıralı gelmeli, yoksa sayfalar arasında kayıtlar karışabilir.
    /// </summary>
    public static async Task<SayfaliListe<T>> OlusturAsync(IQueryable<T> sorgu, int sayfa, int sayfaBoyutu)
    {
        var toplam = await sorgu.CountAsync();
        var sonSayfa = Math.Max(1, (int)Math.Ceiling(toplam / (double)sayfaBoyutu));
        sayfa = Math.Clamp(sayfa, 1, sonSayfa);
        var ogeler = await sorgu.Skip((sayfa - 1) * sayfaBoyutu).Take(sayfaBoyutu).ToListAsync();
        return new SayfaliListe<T>(ogeler, sayfa, sayfaBoyutu, toplam);
    }
}
