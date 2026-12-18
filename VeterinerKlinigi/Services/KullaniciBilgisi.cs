using System.Security.Claims;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Services;

/// <summary>
/// İşlemi kimin yaptığını servislere taşıyan küçük nesne.
/// Servis, kullanıcının rolüne ve Id'sine bakarak yetki kontrolü yapar.
///
/// MVC controller'da, REST API'de ve MCP aracında kullanıcı aynı ClaimsPrincipal nesnesinde.
/// Bunu servislere sade bir nesne olarak veriyoruz. Böylece servis HTTP'yi bilmek zorunda kalmaz
/// ve üç yerden de aynı şekilde çağrılır.
/// </summary>
public record KullaniciBilgisi(string Id, bool AdminMi, bool VeterinerMi);

public static class KullaniciBilgisiUzantilari
{
    /// <summary>
    /// Giriş yapmış kullanıcının bilgisini alır. Kullanımı: User.Bilgi()
    /// ClaimTypes.NameIdentifier, AspNetUsers tablosundaki Id'dir.
    /// </summary>
    public static KullaniciBilgisi Bilgi(this ClaimsPrincipal user) => new(
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
        user.IsInRole(Roller.Admin),
        user.IsInRole(Roller.Veteriner));
}
