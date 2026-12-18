using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Klinikte çalışan veteriner hekim.
/// Uzmanlıkları ve verebildiği hizmetler iki ayrı çoka çok ilişkiyle tutulur,
/// müsaitlik saatleri VeterinerMusaitlik tablosunda (bire çok).
///
/// Kullanici'dan neden ayrı bir tablo?
///   Giriş bilgileri (e-posta, parola hash'i, rol) Identity'nin AspNetUsers tablosunda durur.
///   Admin, veteriner ve üye için tek kullanıcı tablosu var.
///   Hekime özel bilgiler (unvan, uzmanlık, müsaitlik, hizmetler) sadece hekimleri ilgilendirdiği
///   için bu tabloda. İkisi KullaniciId ile birbirine bağlı (bire bir).
/// </summary>
public class Veteriner
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    // Hekimin giriş yaptığı kullanıcı hesabı (AspNetUsers.Id, string).
    [Required]
    public string KullaniciId { get; set; } = "";
    public Kullanici? Kullanici { get; set; }

    [Required, StringLength(100)]
    public string AdSoyad { get; set; } = "";

    // "Uzm. Vet. Hek." gibi
    [StringLength(50)]
    public string? Unvan { get; set; }

    [StringLength(30)]
    public string? Telefon { get; set; }

    // Pasif hekim yeni randevu alamaz, eski kayıtları korunur.
    public bool Aktif { get; set; } = true;

    // İlişkiler
    public List<Uzmanlik> Uzmanliklar { get; set; } = [];          // çoka çok
    public List<Hizmet> Hizmetler { get; set; } = [];              // çoka çok
    public List<VeterinerMusaitlik> Musaitlikler { get; set; } = []; // bire çok
    public List<Randevu> Randevular { get; set; } = [];            // bire çok
}
