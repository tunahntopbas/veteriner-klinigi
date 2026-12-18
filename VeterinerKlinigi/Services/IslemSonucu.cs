namespace VeterinerKlinigi.Services;

/// <summary>
/// Servis metotlarının ortak dönüş tipi: işlem başarılı mı, değilse nedeni ne?
///
/// Exception yerine bu nesneyi kullanıyoruz, çünkü "hekim o saatte dolu" bir hata değil,
/// bir iş kuralı sonucu. Aynı sonuç üç yerde farklı gösterilir:
///     - MVC controller: ModelState.AddModelError ile formda kırmızı yazı
///     - REST API: 400 Bad Request (kayıt bulunamadıysa 404) ve açıklama
///     - MCP aracı: yapay zekânın okuyabileceği açıklama metni
/// </summary>
public class IslemSonucu
{
    public bool Basarili { get; init; }

    // Başarısızsa kullanıcıya gösterilecek açıklama.
    public string? Hata { get; init; }

    // Kayıt yok ya da kullanıcının bu kayda erişim yetkisi yok.
    // İkisini bilerek ayırmıyoruz. Başkasının hayvanı için "yetkin yok" dersek
    // o id'de bir kayıt olduğunu belli etmiş oluruz. İkisinde de 404 döner.
    public bool Bulunamadi { get; init; }

    public static IslemSonucu Tamam() => new() { Basarili = true };
    public static IslemSonucu Basarisiz(string hata) => new() { Hata = hata };
    public static IslemSonucu KayitYok() => new() { Bulunamadi = true, Hata = "Kayıt bulunamadı." };
}

/// <summary>Başarılıysa bir veri de taşıyan sürüm (örneğin oluşturulan randevu).</summary>
public class IslemSonucu<T> : IslemSonucu
{
    public T? Veri { get; init; }

    public static IslemSonucu<T> Tamam(T veri) => new() { Basarili = true, Veri = veri };
    public new static IslemSonucu<T> Basarisiz(string hata) => new() { Hata = hata };
    public new static IslemSonucu<T> KayitYok() => new() { Bulunamadi = true, Hata = "Kayıt bulunamadı." };
}
