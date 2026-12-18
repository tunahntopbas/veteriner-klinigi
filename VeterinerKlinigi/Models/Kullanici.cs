using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Sisteme giriş yapan her kişi: admin, veteriner ve üye (hayvan sahibi).
///
/// IdentityUser'dan türediği için Id, Email, UserName, PasswordHash gibi alanlar hazır gelir,
/// biz sadece AdSoyad ekledik. Tablo adı AspNetUsers.
///
/// Admin ve üyeler için ayrı tablo yok. Kişinin rolü AspNetRoles (rol listesi) ve
/// AspNetUserRoles (kullanıcı ve rol eşleşmesi) tablolarından anlaşılır.
/// Böylece giriş, parola ve kilitleme işlemleri herkes için aynı şekilde çalışır.
/// </summary>
public class Kullanici : IdentityUser
{
    [Required, StringLength(100)]
    public string AdSoyad { get; set; } = "";

    // Bir sahip birden fazla hayvan kaydedebilir (bire çok).
    public List<EvcilHayvan> EvcilHayvanlar { get; set; } = [];
}
