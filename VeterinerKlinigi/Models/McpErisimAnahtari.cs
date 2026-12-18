using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Kullanıcının bir yapay zekâ asistanını (Claude Desktop, VS Code, MCP Inspector)
/// kendi hesabına bağlamak için ürettiği erişim anahtarı.
///
/// MCP araçları sadece anahtarın sahibi olan kullanıcının verisini döndürür.
/// Anahtarın kendisi veritabanına yazılmaz, sadece SHA-256 özeti (hash) saklanır.
/// Anahtar üretildiği anda kullanıcıya bir kez gösterilir. Veritabanı ele geçirilse bile
/// hash'ten anahtar bulunamaz (parolalardaki mantığın aynısı).
/// </summary>
public class McpErisimAnahtari
{
    public int Id { get; set; }

    [Required]
    public string KullaniciId { get; set; } = "";
    public Kullanici? Kullanici { get; set; }

    // Kullanıcının verdiği isim: "Claude Desktop", "VS Code" gibi.
    [Required, StringLength(60)]
    public string Ad { get; set; } = "";

    // Anahtarın SHA-256 özeti (64 karakter hex).
    [Required, StringLength(64)]
    public string AnahtarHash { get; set; } = "";

    // Listede tanımak için anahtarın ilk birkaç karakteri ("vk_3fA9..." gibi).
    [Required, StringLength(16)]
    public string OnEk { get; set; } = "";

    public DateTime OlusturmaZamani { get; set; }
    public DateTime? SonKullanimZamani { get; set; }

    // Kullanıcı anahtarı iptal ederse true olur ve anahtar artık çalışmaz.
    public bool IptalEdildi { get; set; }
}
