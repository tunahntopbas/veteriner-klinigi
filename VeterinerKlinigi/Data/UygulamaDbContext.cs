using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Uygulamanın veritabanıyla konuşan sınıf (EF Core).
///
/// IdentityDbContext&lt;Kullanici&gt;'dan türediği için Identity'nin tabloları
/// (AspNetUsers, AspNetRoles, AspNetUserRoles ...) hazır gelir,
/// biz kendi tablolarımızı DbSet olarak ekliyoruz.
///
/// Code First: tabloları SQL ile değil, bu sınıflardan migration üreterek oluşturuyoruz:
///   dotnet ef migrations add IlkOlusturma
///   dotnet ef database update
/// </summary>
public class UygulamaDbContext : IdentityDbContext<Kullanici>
{
    // Bağlantı ayarlarını (PostgreSQL ve bağlantı dizesi) Program.cs'teki AddDbContext verir,
    // bu sınıfın bunları bilmesi gerekmez.
    public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options) : base(options)
    {
    }

    // Her DbSet veritabanında bir tablo.
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();
    public DbSet<McpErisimAnahtari> McpErisimAnahtarlari => Set<McpErisimAnahtari>();

    /// <summary>
    /// Bütün DateTime alanları için ortak ayar.
    /// Npgsql normalde DateTime'ı "timestamp with time zone" yapar ve UTC ister.
    /// Randevu saatleri kliniğin yerel saati ("14:30'da gel"), saat dilimi dönüşümü
    /// istemiyoruz. Bu yüzden hepsi "timestamp without time zone".
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveColumnType("timestamp without time zone");
        configurationBuilder.Properties<DateTime?>().HaveColumnType("timestamp without time zone");
    }

    /// <summary>
    /// İlişkiler, benzersiz alanlar ve silme davranışları (Fluent API).
    /// </summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarının kurulması için base çağrısı gerekli.
        base.OnModelCreating(builder);

        // Veteriner
        builder.Entity<Veteriner>(e =>
        {
            // Bir kullanıcı hesabı en fazla bir hekime bağlanabilir (bire bir).
            e.HasIndex(v => v.KullaniciId).IsUnique();
            e.HasOne(v => v.Kullanici).WithMany().HasForeignKey(v => v.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            // Çoka çok ilişkiler. Ara tablo adlarını kendimiz veriyoruz.
            e.HasMany(v => v.Uzmanliklar).WithMany(u => u.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));
            e.HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));
        });

        // Klinik çalışma saati: her gün için tek satır
        builder.Entity<CalismaSaati>()
            .HasIndex(c => new { c.KlinikId, c.Gun }).IsUnique();

        // Aynı uzmanlık adı iki kez eklenemesin
        builder.Entity<Uzmanlik>().HasIndex(u => u.Ad).IsUnique();

        // Evcil hayvanın sahibi
        builder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip).WithMany(k => k.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Aşı kaydını ekleyen kullanıcı
        // Ekleyen hesap silinirse (örneğin hekim) kayıt kalır, alan boşalır ve kayıt "klinik kaydı" sayılır.
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.EkleyenKullanici).WithMany()
            .HasForeignKey(a => a.EkleyenKullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        // Randevu
        builder.Entity<Randevu>(e =>
        {
            // Randevusu olan hizmet ya da hekim silinemez (Restrict).
            // Geçmiş randevular ve ciro raporu kaybolmasın.
            e.HasOne(r => r.Hizmet).WithMany().HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Veteriner).WithMany(v => v.Randevular).HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.EvcilHayvan).WithMany(h => h.Randevular).HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            // Çakışma sorgusu hekime ve zaman aralığına baktığı için bu sütunlara indeks ekliyoruz.
            e.HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });
        });

        // Muayene notu: randevu başına en fazla bir tane
        builder.Entity<MuayeneNotu>()
            .HasOne(m => m.Randevu).WithOne(r => r.MuayeneNotu)
            .HasForeignKey<MuayeneNotu>(m => m.RandevuId)
            .OnDelete(DeleteBehavior.Cascade);

        // MCP anahtarı: hash ile hızlı ve benzersiz arama
        builder.Entity<McpErisimAnahtari>(e =>
        {
            e.HasIndex(a => a.AnahtarHash).IsUnique();
            e.HasOne(a => a.Kullanici).WithMany().HasForeignKey(a => a.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
