using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Veritabanı bağlantısı geçici olarak koparsa (örneğin PostgreSQL konteyneri yeniden başladıysa
/// ve havuzdaki eski bağlantılar geçersiz kaldıysa) EF Core işlemi baştan dener. Ayar Program.cs'te:
/// UseNpgsql(..., o => o.EnableRetryOnFailure(...)).
///
/// Bu ayar açıkken elle açılan transaction (BeginTransactionAsync) bir "yürütme stratejisi"
/// içinde çalışmak zorunda, yoksa EF hata verir. Tekrar denemede ilk denemeden kalan
/// değişiklikler iki kez yazılmasın diye izleyici temizlenir. Bu yüzden işlemde kullanılan
/// kayıtlar lambda'nın içinde okunmalı.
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
