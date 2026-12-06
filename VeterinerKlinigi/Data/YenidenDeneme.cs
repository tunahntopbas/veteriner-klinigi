using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Veritabanı bağlantısı geçici olarak koparsa (ör. PostgreSQL konteyneri yeniden başladı,
/// havuzdaki eski bağlantılar artık geçersiz) EF Core işlemi baştan dener. Ayar Program.cs'te:
/// UseNpgsql(..., o => o.EnableRetryOnFailure(...)).
///
/// DİKKAT: Bu ayar açıkken elle açılan transaction (BeginTransactionAsync) bir "yürütme stratejisi"
/// içinde çalışmak zorunda; yoksa EF hata verir. Tekrar denemede ilk denemenin yarım kalan
/// değişiklikleri (eklenmiş ama kaydedilmemiş nesneler) iki kez yazılmasın diye izleyici temizlenir,
/// bu yüzden işlem içinde kullanılan kayıtlar lambda'nın içinde okunmalıdır.
/// </summary>
public static class YenidenDeneme
{
    public static Task<T> YenidenDenenebilirAsync<T>(this DbContext db, Func<Task<T>> islem) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            return await islem();
        });

    public static Task YenidenDenenebilirAsync(this DbContext db, Func<Task> islem) =>
        db.YenidenDenenebilirAsync(async () => { await islem(); return true; });
}
