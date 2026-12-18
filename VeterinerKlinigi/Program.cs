using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Scalar.AspNetCore;
using VeterinerKlinigi.Mcp;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------
// Kültür (dil ve biçim) ayarı
// Tarih ve gün adları Türkçe (tr-TR) görünsün. Ama tr-TR'de ondalık ayırıcı virgül,
// tarayıcıdaki <input type="number"> ve jquery.validate ise nokta gönderiyor ("450.50").
// Sunucu "450.50"yi virgül bekleyerek okursa ücret 45050 olur ya da hata verir.
// Bu yüzden Türkçe kültürü kopyalayıp sadece sayı ayırıcılarını değiştiriyoruz.
// ---------------------------------------------------------------
var kultur = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = " ";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.CurrencyGroupSeparator = " ";
CultureInfo.DefaultThreadCurrentCulture = kultur;
CultureInfo.DefaultThreadCurrentUICulture = kultur;

// ---------------------------------------------------------------
// 1) Servis kayıtları. builder.Build()'dan önce yapılmalı.
// ---------------------------------------------------------------
// MVC (controller ve view) ile REST API controller'ları aynı altyapıyı kullanır.
builder.Services.AddControllersWithViews()
    .AddJsonOptions(o =>
        // API cevaplarında enum'lar sayı yerine metin olarak gitsin ("Bekliyor" gibi).
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// REST API belgesi
// AddOpenApi, [ApiController] uçlarını tarayıp /openapi/v1.json belgesini üretir.
// Scalar bu belgeyi okuyup /scalar adresinde deneme yapılabilen bir sayfa gösterir.
builder.Services.AddOpenApi();

// Veritabanı: PostgreSQL ve EF Core
// Bağlantı dizesi appsettings.json'da değil, user-secrets içinde duruyor
// (parola GitHub'a gitmesin diye). Ayar adı: ConnectionStrings:VarsayilanBaglanti
var baglantiDizesi = builder.Configuration.GetConnectionString("VarsayilanBaglanti")
    ?? throw new InvalidOperationException(
        "Bağlantı dizesi bulunamadı. README'deki 'dotnet user-secrets set' adımını yapın.");

// AddDbContext, DbContext'i scoped kaydeder, yani her HTTP isteği kendi DbContext'ini alır.
// EnableRetryOnFailure: veritabanı yeniden başlarsa (örneğin Docker kapatılıp açıldıysa) kopmuş
// bağlantı yüzünden ilk istekler 500 vermesin diye EF birkaç kez tekrar dener. Elle açılan
// transaction'lar bu yüzden Data/YenidenDeneme.cs üzerinden çalışır.
builder.Services.AddDbContext<UygulamaDbContext>(options => options.UseNpgsql(baglantiDizesi,
    npgsql => npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(2), errorCodesToAdd: null)));

// Kimlik (ASP.NET Core Identity)
// Tek kullanıcı tablosu (Kullanici) var, kişiler rollerle ayrılıyor.
builder.Services
    .AddIdentity<Kullanici, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;               // aynı e-postayla iki hesap olmaz
        options.SignIn.RequireConfirmedAccount = false;        // e-posta onayı yok (mail sunucusu yok)
        options.Lockout.MaxFailedAccessAttempts = 5;           // 5 hatalı denemede hesap kilitlenir
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        // Parola kuralları Identity'nin varsayılanı: en az 6 karakter, büyük ve küçük harf, rakam, sembol.
    })
    .AddEntityFrameworkStores<UygulamaDbContext>()   // kullanıcılar bizim DbContext'te (PostgreSQL) tutulur
    .AddDefaultTokenProviders();

// Giriş çerezi (cookie) ayarları
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";                 // giriş yapmamış kullanıcı buraya gider
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi"; // rolü yetmeyen kullanıcı buraya gider
    options.ReturnUrlParameter = "donusAdresi";
    options.Cookie.HttpOnly = true;                      // JavaScript çerezi okuyamaz (XSS'e karşı)
    options.Cookie.SameSite = SameSiteMode.Lax;          // başka sitelerden gelen POST isteklerinde çerez gönderilmez (CSRF'e karşı)
    options.SlidingExpiration = true;

    // REST API'ye giriş yapmadan istek gelirse HTML giriş sayfasına yönlendirmiyoruz (302),
    // doğru durum kodunu dönüyoruz: 401 ya da 403.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Servis katmanı (iş kuralları)
// MVC controller'ları, REST API ve MCP araçları aynı servisleri kullanır.
//
// Yaşam süresi (DI lifetime):
//   AddScoped: her HTTP isteği için bir nesne oluşur. DbContext scoped olduğu için onu
//              kullanan servisler de scoped olmalı. Singleton bir servis scoped DbContext'i
//              tutarsa istekler arasında veri karışır.
builder.Services.AddScoped<IKlinikServisi, KlinikServisi>();
builder.Services.AddScoped<IHizmetServisi, HizmetServisi>();
builder.Services.AddScoped<IUzmanlikServisi, UzmanlikServisi>();
builder.Services.AddScoped<IVeterinerServisi, VeterinerServisi>();
builder.Services.AddScoped<IEvcilHayvanServisi, EvcilHayvanServisi>();
builder.Services.AddScoped<IAsiServisi, AsiServisi>();
builder.Services.AddScoped<IMusaitlikServisi, MusaitlikServisi>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IRaporServisi, RaporServisi>();
builder.Services.AddScoped<IOzetServisi, OzetServisi>();      // ana sayfa özetleri
builder.Services.AddScoped<IMcpAnahtarServisi, McpAnahtarServisi>();

// ---------------------------------------------------------------
// MCP sunucusu
// ---------------------------------------------------------------
// 1) Yeni kimlik doğrulama şeması: "Authorization: Bearer vk_..." (Mcp/McpAnahtarKimlikDogrulama.cs).
//    Varsayılan şema Identity'nin çerezi olarak kalıyor, bu şema sadece /mcp ucunda kullanılıyor.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarKimlikDogrulama>(McpAnahtarKimlikDogrulama.SemaAdi, null);

// 2) Yetki politikası: "McpErisimi", Bearer anahtarla kimliği doğrulanmış herhangi bir kullanıcı.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpErisimi", policy => policy
        .AddAuthenticationSchemes(McpAnahtarKimlikDogrulama.SemaAdi)
        .RequireAuthenticatedUser());

// 3) MCP araçları HttpContext.User'a (anahtarın sahibine) ulaşabilsin diye.
builder.Services.AddHttpContextAccessor();

// 4) MCP sunucusu: Streamable HTTP ve Mcp/KlinikAraclari.cs içindeki araçlar.
//    Stateless: her istek bağımsız, oturum tutulmaz, kimlik her istekte yeniden doğrulanır.
builder.Services.AddMcpServer(o => o.ServerInfo = new() { Name = "pati-veteriner-klinigi", Version = "1.0.0" })
    .WithHttpTransport(o => o.Stateless = true)
    .WithTools<KlinikAraclari>();

var app = builder.Build();

// ---------------------------------------------------------------
// Uygulama açılırken migration'lar uygulanır, roller, admin ve örnek veriler eklenir.
// ---------------------------------------------------------------
await VeriTohumlayici.TohumlaAsync(app.Services);

// "dotnet run -- --demo-yenile" ile başlatılırsa örnek randevu, aşı ve muayene notları bugüne göre yeniden yazılır
// (kullanıcılar silinmez). Bayrak yoksa hiçbir şey yapılmaz. Ayrıntı: Data/DemoVerisi.cs
if (args.Contains(DemoVerisi.Bayrak))
    await DemoVerisi.YenileAsync(app.Services);

// ---------------------------------------------------------------
// 2) Middleware sırası önemli.
// ---------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Sayfa isteklerinde 404 ve 403 gibi boş cevaplar yerine Türkçe hata sayfası gösterilir.
// /api ve /mcp hariç, onlar JSON ve durum kodu ile cevap vermeye devam etmeli.
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseStatusCodePagesWithReExecute("/Home/Durum/{0}"));

// Doğru sıra: Routing, Authentication, Authorization
//   UseRouting: isteğin hangi endpoint'e gideceğini belirler
//   UseAuthentication: çerezi (ya da MCP anahtarını) okuyup isteği yapanın kim olduğunu bulur (HttpContext.User)
//   UseAuthorization: [Authorize] bu kişiye izin veriyor mu, ona karar verir
// UseAuthentication unutulursa herkes anonim görünür ve korumalı sayfalar hep giriş ister.
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// REST API belgesi ve arayüzü: /openapi/v1.json ve /scalar
app.MapOpenApi();
app.MapScalarApiReference(o => o.WithTitle("Pati Veteriner Kliniği — REST API"));

// REST API controller'ları attribute routing kullanır ([Route("api/...")]).
app.MapControllers();

// MCP ucu: POST /mcp. Anahtarsız istek 401 alır.
app.MapMcp("/mcp").RequireAuthorization("McpErisimi");

// Area'lar (Admin, Hekim) için rota. Genel rotadan önce tanımlanmalı.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id:int?}");

// {id:int?}: id varsa sayı olmalı, /Randevu/Detay/abc temiz bir 404 verir.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id:int?}")
    .WithStaticAssets();

app.Run();
