using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// MCP erişim anahtarlarını üretir, listeler, iptal eder ve doğrular. MCP ucu bu anahtarlarla korunur.
///
/// Nasıl çalışıyor:
///   1) Kullanıcı Profil sayfasında "Yeni anahtar üret" der.
///   2) Rastgele bir anahtar üretilir ("vk_" ve 43 karakter). Kullanıcıya sadece bir kez gösterilir.
///   3) Veritabanına anahtarın kendisi değil SHA-256 özeti yazılır.
///   4) Yapay zekâ istemcisi her istekte "Authorization: Bearer vk_..." başlığını gönderir.
///   5) Mcp/McpAnahtarKimlikDogrulama.cs başlıktaki anahtarın özetini veritabanında arar.
///      Bulursa istek o kullanıcı adına yapılmış sayılır (HttpContext.User dolar).
/// </summary>
public interface IMcpAnahtarServisi
{
    Task<(McpErisimAnahtari Kayit, string AcikAnahtar)> UretAsync(string kullaniciId, string ad);
    Task<List<McpErisimAnahtari>> ListeleAsync(string kullaniciId);
    Task<IslemSonucu> IptalEtAsync(int id, string kullaniciId);
    Task<string?> DogrulaAsync(string acikAnahtar);
}

public class McpAnahtarServisi : IMcpAnahtarServisi
{
    private const string OnEkMetni = "vk_";
    private readonly UygulamaDbContext _db;

    public McpAnahtarServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<(McpErisimAnahtari Kayit, string AcikAnahtar)> UretAsync(string kullaniciId, string ad)
    {
        // 32 baytlık güvenli rastgele sayı üretilip URL'de sorun çıkarmayan Base64 metne çevrilir.
        // Random sınıfı tahmin edilebilir olduğu için güvenlik işlerinde kullanılmaz.
        var rastgele = RandomNumberGenerator.GetBytes(32);
        var acikAnahtar = OnEkMetni + Convert.ToBase64String(rastgele)
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

        var kayit = new McpErisimAnahtari
        {
            KullaniciId = kullaniciId,
            Ad = ad.Trim(),
            AnahtarHash = HashHesapla(acikAnahtar),
            OnEk = acikAnahtar[..8],          // listede anahtarı tanımak için, örneğin "vk_AbCdE"
            OlusturmaZamani = DateTime.Now
        };
        _db.McpErisimAnahtarlari.Add(kayit);
        await _db.SaveChangesAsync();

        return (kayit, acikAnahtar);          // anahtarın kendisi sadece burada, bir kez döner
    }

    public async Task<List<McpErisimAnahtari>> ListeleAsync(string kullaniciId) =>
        await _db.McpErisimAnahtarlari
            .Where(a => a.KullaniciId == kullaniciId)
            .OrderByDescending(a => a.OlusturmaZamani)
            .AsNoTracking()
            .ToListAsync();

    public async Task<IslemSonucu> IptalEtAsync(int id, string kullaniciId)
    {
        // Kullanıcı sadece kendi anahtarını iptal edebilir.
        var anahtar = await _db.McpErisimAnahtarlari.FirstOrDefaultAsync(a => a.Id == id && a.KullaniciId == kullaniciId);
        if (anahtar is null)
            return IslemSonucu.KayitYok();
        anahtar.IptalEdildi = true;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    /// <summary>Anahtar geçerliyse sahibinin kullanıcı Id'sini döner, değilse null.</summary>
    public async Task<string?> DogrulaAsync(string acikAnahtar)
    {
        if (string.IsNullOrWhiteSpace(acikAnahtar) || !acikAnahtar.StartsWith(OnEkMetni))
            return null;

        var hash = HashHesapla(acikAnahtar);
        // AnahtarHash benzersiz olduğu için SingleOrDefault kullanıyoruz. Aynı özetten iki kayıt olursa
        // bu bir veri hatasıdır ve sessizce ilkini almak yerine hata verilir. Kayıt yoksa null döner.
        var anahtar = await _db.McpErisimAnahtarlari
            .SingleOrDefaultAsync(a => a.AnahtarHash == hash && !a.IptalEdildi);
        if (anahtar is null)
            return null;

        // Asistan her araç çağrısında anahtarı gönderir. Her istekte veritabanına yazmamak için
        // son kullanım zamanı en fazla dakikada bir güncellenir (profilde dakika olarak gösteriliyor).
        var simdi = DateTime.Now;
        if (anahtar.SonKullanimZamani is null || simdi - anahtar.SonKullanimZamani.Value >= TimeSpan.FromMinutes(1))
        {
            anahtar.SonKullanimZamani = simdi;
            await _db.SaveChangesAsync();
        }
        return anahtar.KullaniciId;
    }

    // SHA-256 ile 64 karakterlik hex özet. Aynı girdi hep aynı özeti verir, özetten anahtar bulunamaz.
    private static string HashHesapla(string metin) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(metin))).ToLowerInvariant();
}
