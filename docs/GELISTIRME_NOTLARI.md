# Geliştirme Notları

Bu dosya projenin "defteri"dir: ödevin her maddesinin kodda **nerede** karşılandığı, mimarinin özeti, adım adım ne yapıldığı
ve sunumda gelebilecek soruların cevapları burada. Kod içinde de her madde `// ÖDEV 4.2 — ...` biçiminde yorumla işaretlidir;
VS Code'da `Ctrl+Shift+F` → `ÖDEV 4.2` araması ilgili tüm yerleri bulur.

> Dosya yolları `VeterinerKlinigi/` proje klasörüne göredir. Satır numaraları yazıldığı andaki hâlidir; kod değişirse kayabilir,
> o durumda `ÖDEV x.y` araması yine doğru yeri bulur.

---

## 1. Ödev İsterleri Kontrol Listesi

Durum: ✅ tamam · 🔁 süreç içinde elle yapılacak iş

### 1. Klinik Tanımlamaları

| Madde | İster | Durum | Nerede |
|---|---|---|---|
| 1.1 | Klinikler yetki çerçevesinde tanımlanabilir (tek klinik kabulü) | ✅ | `Models/Klinik.cs` · `Services/KlinikServisi.cs` · `Areas/Admin/Controllers/KlinikController.cs` (yalnız Admin) · `Areas/Admin/Views/Klinik/Index.cshtml` |
| 1.2 | Çalışma saatleri | ✅ | `Models/CalismaSaati.cs` (gün başına bir satır, `Kapali`) · `KlinikController` · seed: `Data/VeriTohumlayici.cs:99` · ana sayfada gösterim `Views/Home/Index.cshtml` |
| 1.2 | Hizmetler, süre ve ücretleri | ✅ | `Models/Hizmet.cs` (`SureDakika`, `Ucret numeric(10,2)`) · `Services/HizmetServisi.cs` · `Areas/Admin/Controllers/HizmetController.cs` · herkese açık liste `HomeController.Hizmetler` |

### 2. Veteriner Hekim Yönetimi

| Madde | İster | Durum | Nerede |
|---|---|---|---|
| 2.1 | Hekimler tanımlanabilir | ✅ | `Models/Veteriner.cs` · `Services/VeterinerServisi.cs` (hekim + giriş hesabı + "Veteriner" rolü tek transaction) · `Areas/Admin/Controllers/VeterinerController.cs` |
| 2.2 | Uzmanlık alanları ve verebildiği hizmetler | ✅ | `Models/Uzmanlik.cs` · çoka çok: `Data/UygulamaDbContext.cs:67` (`VeterinerUzmanliklari`, `VeterinerHizmetleri`) · formda çoklu seçim `Areas/Admin/Views/Veteriner/Form.cshtml` · `UzmanlikController` |
| 2.3 | Müsaitlik saatleri; sahipler yalnız bu aralıklara randevu alır | ✅ | `Models/VeterinerMusaitlik.cs` · ekle/sil `VeterinerController.cs:174` · kontrol `Services/MusaitlikServisi.cs:101` (başlangıç VE bitiş aynı aralığın içinde olmalı) |

### 3. Hayvan Sahibi ve Evcil Hayvan

| Madde | İster | Durum | Nerede |
|---|---|---|---|
| 3.1 | Sahipler üye olur, birden fazla hayvan kaydeder | ✅ | Kayıt `Controllers/HesapController.cs` · `Models/Kullanici.cs:22` (1 → çok) · `Models/EvcilHayvan.cs` (`SahipId`) |
| 3.2 | Tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf | ✅ (fotoğraf hariç) | `Models/EvcilHayvan.cs` · `ViewModels/UyeVM.cs` · `Controllers/EvcilHayvanController.cs`. Fotoğraf ödevde isteğe bağlıydı; 17.12'de kapsam dışı bırakıldı ve kaldırıldı (bkz. adım 50). |
| 3.3 | Aşı kayıtları (ad, yapıldığı tarih, sonraki doz) | ✅ | `Models/AsiKaydi.cs` · `Services/AsiServisi.cs` · `Controllers/AsiKaydiController.cs` · `Views/AsiKaydi/Form.cshtml` |
| 3.4 | Tamamlanan randevuya hekim muayene notu | ✅ | `Models/MuayeneNotu.cs` (RandevuId unique → 1:0..1) · `Services/RandevuServisi.cs:274` (yalnız kendi hekimi, yalnız Tamamlandi) · `Areas/Hekim/Controllers/RandevuController.cs` · `Areas/Hekim/Views/Randevu/MuayeneNotu.cshtml` |

### 4. Randevu Sistemi

| Madde | İster | Durum | Nerede |
|---|---|---|---|
| 4.1 | Hayvan, hizmet ve uygun hekim seçerek randevu | ✅ | `Controllers/RandevuController.cs` (Olustur) · `Views/Randevu/Form.cshtml` (tarih+hizmet seçilince API'den boş saat düğmeleri) · `Services/RandevuServisi.cs:78` `OlusturAsync` |
| 4.2 | Müsaitlik + önceki randevular; uygun değilse uyar; hizmet süresi dahil | ✅ | `Services/MusaitlikServisi.cs` `RandevuUygunMuAsync`: bitiş = başlangıç + süre (`:84`), klinik saati (`:92`), müsaitlik (`:101`), çakışma (`:122`, formül `:124`). Uyarı formda: `RandevuController.cs:89` (`ModelState.AddModelError`) |
| 4.3 | Detaylar saklanır (hizmet, süre, ücret, hekim, hayvan, tarih/saat) | ✅ | `Models/Randevu.cs:36` (süre/ücret kopyası) · `RandevuServisi.cs:116-117` · `Views/Shared/_RandevuBilgileri.cshtml` |
| 4.4 | "Bekliyor" ile oluşur; Admin veya ilgili veteriner onaylar/reddeder | ✅ | `Models/RandevuDurumu.cs` · `RandevuServisi.cs:118` (Bekliyor), `:193` durum makinesi, `:320` `GecisGecerliMi` · Admin: `Areas/Admin/Controllers/RandevuController.cs` · Hekim: `Areas/Hekim/Controllers/RandevuController.cs` |

### 5. Raporlama — REST API

| Madde | İster | Durum | Nerede |
|---|---|---|---|
| 5.1 | REST API ile veritabanı iletişimi | ✅ | `Controllers/Api/*.cs` (5 controller). Okuma + yazma (`POST /api/randevular`). Site içi tüketim: `Views/Home/Index.cshtml` (ana sayfadaki canlı boş saatler), `Views/Home/Hekimler.cshtml:22`, `Views/Randevu/Form.cshtml:194`, `Views/EvcilHayvan/Detay.cshtml:145`, `Areas/Admin/Views/Rapor/Index.cshtml:122` |
| 5.2 | API'de LINQ ile filtreleme — **4 örneğin dördü de var** (+ hekime göre rapor, `RaporServisi.HekimOzetiAsync`) | ✅ | Tüm hekimler + uzmanlık filtresi `VeterinerlerApiController.cs:42` · Tarih+hizmet için uygun hekimler `VeterinerlerApiController.cs:75` → `MusaitlikServisi.cs:161` · Aşı geçmişi/yaklaşan `EvcilHayvanlarApiController` → `AsiServisi.cs:75` · Hizmete göre sayı + ciro (GroupBy) `RaporlarApiController` → `Services/RaporServisi.cs` |
| 5.3 | Entity yerine DTO; doğru durum kodları | ✅ | `Dtos/ApiDtolari.cs:6`, `Dtos/DtoDonusturucu.cs` · 200/201 `RandevularApiController.cs:84` (`CreatedAtAction`) · 400 `:79` · 404 `:52` · 401/403 `Program.cs:82` · Belgeleme `/scalar` (`Program.cs:186-187`) |

### 6. MCP

| Madde | İster | Durum | Nerede |
|---|---|---|---|
| 6.1 | AI asistanının çağırabileceği MCP sunucusu | ✅ | `Program.cs:123-143` (kayıt), `Program.cs:193` (`MapMcp("/mcp")`) · `Mcp/KlinikAraclari.cs` |
| 6.2 | En az 3 araç, en az biri yazan | ✅ | 6 araç: `hizmetler`, `hayvanlarim`, `randevularim`, `uygun_saatler` (`KlinikAraclari.cs:100`), `asi_takvimi` (`:131`), **`randevu_olustur`** (`:177`, yazan; çakışmada nedeni döner) |
| 6.3 | MCP, MVC ve REST aynı servis katmanı | ✅ | `randevu_olustur` → `RandevuServisi.OlusturAsync` (`KlinikAraclari.cs:213`) = `RandevuController` = `RandevularApiController`. `uygun_saatler` = `/api/veterinerler/uygun` = randevu formu → `MusaitlikServisi.UygunHekimleriGetirAsync`. `asi_takvimi` = `/api/evcil-hayvanlar/{id}/asilar` → `AsiServisi.AsiTakvimiAsync` |
| 6.4 | MCP ucu yetkilendirmeli; yalnız ilgili kullanıcının verisi | ✅ | Bearer anahtar: `Mcp/McpAnahtarKimlikDogrulama.cs` · `Services/McpAnahtarServisi.cs` (yalnız SHA-256 özet saklanır) · `Models/McpErisimAnahtari.cs` · politika `Program.cs:131` · anahtar üretme `Controllers/ProfilController.cs` · veri süzme `KlinikAraclari.cs:22` (`KullaniciBilgisi` → servis) |
| 6.5 | ModelContextProtocol.AspNetCore; MCP Inspector ile test | ✅ | Paket `VeterinerKlinigi.csproj` (2.4.0) · Inspector çıktısı `docs/ekran-goruntuleri/17-mcp-inspector-cli.png` · bağlanma: README §7.3, `.vscode/mcp.json` |

### Projeden Beklenenler

| İster | Durum | Nerede |
|---|---|---|
| Front-End | ✅ | Razor + Bootstrap 5 + jQuery; `Views/Shared/_Layout.cshtml` (role göre menü, mobilde offcanvas), `wwwroot/css/site.css` (tasarım dili), `wwwroot/js/site.js` (kaydırma animasyonu), `wwwroot/fonts/` |
| Tam CRUD: Hizmet | ✅ | `Areas/Admin/Controllers/HizmetController.cs` (Index, Detay, Ekle, Duzenle, Sil) |
| Tam CRUD: Veteriner | ✅ | `Areas/Admin/Controllers/VeterinerController.cs` |
| Tam CRUD: Evcil Hayvan | ✅ | `Controllers/EvcilHayvanController.cs` |
| Tam CRUD: Aşı Kaydı | ✅ | `Controllers/AsiKaydiController.cs` (liste/detay hayvan detay sayfasında) |
| Tam CRUD: Randevu | ✅ | Üye: `Controllers/RandevuController.cs` (Olustur, Index, Detay, Duzenle, Iptal) · Admin: `Areas/Admin/Controllers/RandevuController.cs` (+ kalıcı Sil) |
| Validation istemci + sunucu | ✅ | `ViewModels/*.cs` DataAnnotations · sunucu `ModelState.IsValid` (her POST) · istemci `_ValidationScriptsPartial` (jquery.validate + unobtrusive), örn. `Views/Hesap/Kayit.cshtml:61` · servis kuralları `ModelState.AddModelError` ile aynı forma |
| Admin paneli | ✅ | `Areas/Admin/` · `Areas/Admin/Controllers/PanelController.cs` (özet sayılar) |
| Kayıt / üye olma | ✅ | `Controllers/HesapController.cs:18`, `Views/Hesap/Kayit.cshtml`; her zaman `Uye` rolü (`HesapController.cs:76`) |
| En az 3 rol; admin `g221210024@sakarya.edu.tr / sau` | ✅ | `Data/Roller.cs` · seed `Data/VeriTohumlayici.cs:21` (parola hash'li) · `[Authorize(Roles = ...)]` her controller'da |
| Authorization (id değiştirerek başkasınınkini görememe) | ✅ | `Services/YetkiSorgulari.cs:24` (`ErisilebilirHayvanlar`), `:39` (`ErisilebilirRandevular`) · test sonuçları README §8 |
| LINQ kullanan en az bir API | ✅ | 5.2 satırına bakın |
| En az 3 araçlı MCP | ✅ | 6.2 satırına bakın |

### Derste işlenen konular → projede nerede (Hafta 9–11)

Ders notlarındaki başlıklar tek tek koda eşlendi. Yollar `VeterinerKlinigi/`'ye göre; satır numaraları yazıldığı günkü hâlidir.

| Hafta | Konu | Projede |
|---|---|---|
| 9 | `Where`, `Select`, `OrderBy` / `ThenBy` | `Services/RandevuServisi.cs:69` (`ListeSorgusu`: süz → sırala → aynı saatte `ThenByDescending(Id)`) |
| 9 | `Skip` / `Take` ile sayfalama | `Services/SayfaliListe.cs:38` (önce `CountAsync`, sonra sayfa kesilir; sayfa sınırlanır) |
| 9 | `First` / `FirstOrDefault` / `Single` / `SingleOrDefault` | `FirstOrDefaultAsync` her serviste; `SingleOrDefaultAsync` → `Services/McpAnahtarServisi.cs:90` (benzersiz hash), `SingleAsync` → `Services/KlinikServisi.cs:32` (tek klinik) |
| 9 | `Any`, `All`, `Contains` | `Services/MusaitlikServisi.cs:80` (`All`: hekim bu hizmeti veriyor mu), `:131` (`Contains`: dolu sayılan durumlar) |
| 9 | `Count`, `Sum`, `Average`, `Min`, `Max` | `Services/RaporServisi.cs:61` (`Average`), `Services/OzetServisi.cs:173` (`SumAsync`), `:109` (`Min`: sıradaki aşıya kalan gün) |
| 9 | `GroupBy` | `Services/RaporServisi.cs:50` (hizmete göre), `Services/OzetServisi.cs` (7 günlük doluluk) |
| 9 | `Distinct` | `Services/RaporServisi.cs:63` (farklı hayvan sayısı → `COUNT(DISTINCT ...)`) |
| 9 | Query syntax ve method syntax | `Services/RaporServisi.cs:86` (hekim raporu `from … group … into g select …`); hizmet raporu aynı işi method syntax ile yapar |
| 9 | Lambda, `Func`, extension method | `Services/YetkiSorgulari.cs:24` (kendi extension method'larımız), `Data/YenidenDeneme.cs:17` (`Func<Task<T>>`) |
| 9 | Anonim tip, `var` | `Services/RaporServisi.cs:50` (`GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })`) |
| 9 | Deferred execution | Sorgular `IQueryable` olarak adım adım kurulur, `ToListAsync` / `CountAsync` çağrılınca çalışır (`RaporServisi.HekimOzetiAsync`, `SayfaliListe`) |
| 10 | `DbContext`, `DbSet`, `AddDbContext`, bağlantı dizesi | `Data/UygulamaDbContext.cs`, `Program.cs:51` (Npgsql + `EnableRetryOnFailure`; dize `user-secrets`'ta) |
| 10 | Code First, migration (`Up` / `Down`), `__EFMigrationsHistory` | `Migrations/…IlkOlusturma.cs`, `Migrations/…AsiKaydiEkleyen.cs`; açılışta `Data/VeriTohumlayici.cs:39` `MigrateAsync` |
| 10 | Seeding | `Data/VeriTohumlayici.cs` (parola hash'i ve rol gerektiği için `HasData` yerine kodla) |
| 10 | Data annotation | `[Required]`, `[StringLength]`, `[Column(TypeName = "numeric(10,2)")]` → `Models/*.cs` |
| 10 | CRUD, change tracking | `Add` / `FindAsync` / `Remove` / `SaveChangesAsync`; güncellemede `Update()` yok: `Services/RandevuServisi.cs:229` |
| 10 | SQL'i elle çalıştırmak, SQL injection | Yalnızca parametreli `ExecuteSqlInterpolatedAsync`: `Services/RandevuServisi.cs:313` (`pg_advisory_xact_lock`) |
| 11 | Foreign key, navigation, bire-çok | Hayvan → randevu, hayvan → aşı (`Models/*.cs`) |
| 11 | Bire-bir, çoka-çok | `Data/UygulamaDbContext.cs:112` (randevu → muayene notu), `:69` (hekim ↔ uzmanlık, hekim ↔ hizmet ara tabloları) |
| 11 | Fluent API, indeks | `Data/UygulamaDbContext.cs` (`HasOne / WithMany / HasForeignKey`, `:63` `HasIndex`) |
| 11 | Delete behavior | `Data/UygulamaDbContext.cs:65` `Restrict` (randevusu olan hizmet/hekim), `Cascade` (hayvan → aşı), `:92` `SetNull` (aşıyı ekleyen hesap) |
| 11 | `Include` / `ThenInclude`, N+1 | `Services/RandevuServisi.cs:51`; çok koleksiyonda `AsSplitQuery` (`Services/VeterinerServisi.cs:45`) |
| 11 | `IQueryable` / `IEnumerable`, veritabanında sorgu | Filtre, `GroupBy`, `Sum`, `Average`, `Distinct` SQL'e çevrilir (rapor tek sorgu) |
| 11 | SQL'e çevrilemeyen ifade | `Services/VeterinerServisi.cs:219`: gün ve saat karşılaştırması bilerek bellekte (`DayOfWeek`, `TimeOnly`) |
| 11 | `async` / `await` | Veritabanına giden bütün action ve servis metotları (`…Async`), `AsNoTracking` okuma sorgularında |

### GitHub ve Teslim

| İster | Durum | Nerede |
|---|---|---|
| Public repo | ✅ | https://github.com/tunahntopbas/veteriner-klinigi |
| İlk commit'te README.md | ✅ | commit `91bb0e1` |
| Düzenli commit; **en az 10 farklı günde 10 commit** | ✅ | 17.12 itibarıyla 15 farklı gün (17.11 → 17.12, bkz. §5). Her gün küçük, gerçek bir değişiklik; commit tarihleri hiç değiştirilmedi. |
| Bağlantı dizesi parolası / API anahtarı depoda yok | ✅ | `.env` `.gitignore`'da · bağlantı dizesi `dotnet user-secrets`'ta (`Program.cs:46`) · depoda yalnız `.env.example` · MCP anahtarları veritabanında yalnız özet olarak |
| Rapor = kökteki README.md (başlık, no, ad, grup, GitHub en başta) | ✅ | `README.md` |
| Tanıtım, ER diyagramı, ekran görüntüleri | ✅ | README §1, §4 (Mermaid), §5 |
| REST uçları + örnek istek/cevap | ✅ | README §6 (gerçek cevaplardan alındı) |
| MCP araçları + MCP istemcisinden çağrı ekran görüntüsü | ✅ | README §7 · `docs/ekran-goruntuleri/17-mcp-inspector-cli.png` |

---

## 2. Mimari Özeti

```
Tarayıcı ──form POST──▶ MVC Controller'lar ─┐
Tarayıcı ──jQuery AJAX─▶ REST API (/api) ───┼──▶ Servis katmanı ──▶ UygulamaDbContext (EF Core) ──▶ PostgreSQL (Docker)
AI asistanı ──JSON-RPC─▶ MCP (/mcp) ────────┘     (iş kuralları)
```

- **Tek proje**, hocanın KampusKitap örneğindeki gibi sade klasörler. Repository / AutoMapper yok.
- **Models** = entity (tablo). **ViewModels** = form modeli (`XxxVM`). **Dtos** = API'nin dışarı verdiği şekil.
- **Services**: her biri `IXxxServisi` + `XxxServisi`. Controller'lar yalnızca servisi çağırır, sonucu gösterir.
  Servisler `IslemSonucu` döner (`Basarili`, `Hata`, `Bulunamadi`); aynı sonucu
  MVC `ModelState`/`NotFound()` ile, REST `400/404` ile, MCP Türkçe metinle gösterir.
- **Kullanıcı bilgisi**: `KullaniciBilgisi(Id, AdminMi, VeterinerMi)` controller'da `User.Bilgi()` ile, MCP'de
  `HttpContext.User`'dan oluşturulup servise geçer. Servisler `HttpContext` bilmez → üç yoldan da aynı çalışır.
- **Areas**: `Admin` (yönetim), `Hekim` (veteriner paneli). Alanın adı "Veteriner" olsaydı `Models.Veteriner` sınıfıyla
  namespace çakışırdı; bu yüzden "Hekim".
- **Kalıplar**: GET/POST çifti, PRG (Post-Redirect-Get) + `TempData["Mesaj"]`, Tag Helper'lı formlar, partial view'lar
  (`_DurumRozeti`, `_RandevuTablosu`, `_RandevuBilgileri`, `_HayvanKarti`).
- **Açılış**: `Data/VeriTohumlayici.cs` migration'ları uygular, rolleri, admin'i ve örnek verileri ekler (yalnızca boşsa).

---

## 3. Adım Günlüğü

| # | Ne yapıldı | Önemli dosyalar | Commit |
|---|---|---|---|
| 1 | README ile ilk commit, public repo | `README.md` | `91bb0e1` |
| 2 | MVC iskeleti, Docker PostgreSQL, paketler, user-secrets | `docker-compose.yml`, `.env.example`, `.gitignore`, `VeterinerKlinigi.csproj` | `fb7a35e` |
| 3 | Entity'ler, DbContext, ilk migration | `Models/*`, `Data/UygulamaDbContext.cs`, `Migrations/` | `239a125` |
| 4 | Identity, 3 rol, örnek veriler, kayıt/giriş | `Program.cs`, `Data/Roller.cs`, `Data/VeriTohumlayici.cs`, `HesapController.cs` | `d10edbe` |
| 5 | Servis katmanı (klinik, hizmet, uzmanlık, hekim, hayvan, aşı, fotoğraf) | `Services/*` | `527a2f1` |
| 6 | Müsaitlik, randevu (çakışma, durumlar, muayene notu), rapor servisleri | `MusaitlikServisi.cs`, `RandevuServisi.cs`, `RaporServisi.cs` | `01293b9` |
| 7 | REST API + DTO + OpenAPI/Scalar | `Controllers/Api/*`, `Dtos/*` | `2d85cd4` |
| 8 | MCP sunucusu, Bearer anahtar, 6 araç | `Mcp/*`, `McpAnahtarServisi.cs` | `02afa23` |
| 9 | Admin paneli | `Areas/Admin/*` | `9b11eb7` |
| 10 | Üye ve hekim sayfaları | `Controllers/*`, `Views/*`, `Areas/Hekim/*` | `6f1df64` |
| 11 | Uçtan uca tarayıcı testi, hata sayfası, tema düzeltmeleri, ekran görüntüleri | `HomeController.Durum`, `site.css`, `docs/ekran-goruntuleri/` | `d444ab5` |
| 12 | **Hata düzeltmesi:** tamamlanan randevu saati boş sayılıyordu → `DoluSayilanDurumlar`'a eklendi. MCP Inspector çıktısı, SQL betiği | `MusaitlikServisi.cs:37`, `docs/veritabani-olusturma.sql` | `e6967d6` |
| 13 | README raporu ve bu dosya | `README.md`, `docs/GELISTIRME_NOTLARI.md` | `8113fac` |
| 14 | **Kod incelemesi düzeltmeleri:** (1) saati gelmemiş randevu "Tamamlandı" yapılamaz (yoksa yarınki randevuya bugünden muayene notu yazılıp ciroya girerdi); (2) saati geçmiş bekleyen randevu onaylanamaz, yalnızca reddedilir; (3) aynı hayvan için de kilit (`pg_advisory_xact_lock(1, hayvanId)`); (4) API'de başkasının hayvanıyla randevu → 404. 47 maddelik uç durum testi geçti | `Services/RandevuServisi.cs` (`DurumDegistirAsync`, `KilitleriAlAsync`), `Controllers/Api/RandevularApiController.cs` | `3c73a71`, `579ffa1` |
| 15 | Hekim paneli ve muayene notu ekran görüntüleri yeni kurala uygun veriyle yeniden alındı (tamamlanan randevu artık geçmiş tarihli) | `docs/ekran-goruntuleri/09-*.png`, `10-*.png` | `aa587cd` |
| 16 | 19.11: kalan takvim ve arayüz planı çıkarıldı (§5) | `docs/GELISTIRME_NOTLARI.md` | `c9ee040` |
| 39 | 08.12: **Hayvan silme kuralı depodaki testlere alındı.** 06.12'de eklenen "muayene geçmişi olan hayvan silinmez" kuralı yalnızca kendi bilgisayarımdaki tarayıcı denemesinde sınanıyordu. `tests/uc_durum_testleri.py`'ye G bölümü eklendi: Mehmet'e geçici bir hayvan eklenir, SQL ile geçmiş tarihli tamamlanmış randevu verilir; silme reddedilir ve mesaj gelir (G1). Randevu iptal durumuna çekilince hayvan randevusuyla birlikte silinir (G2). Test kendi kaydını temizlediği için art arda çalıştırılabiliyor. 69/69. Aynı gün test betiğinin başındaki açıklama ve README §9'daki test kapsamı da yeni kurallara göre güncellendi. | `tests/uc_durum_testleri.py`, `README.md` | `37cb1dc` |
| 40 | 09.12: **Uygun saatler API'sinin hata yanıtları teste alındı.** `GET /api/veterinerler/uygun` geçmiş bir gün için 400, olmayan ya da pasif hizmet için 404 dönüyordu ama bunu sınayan test yoktu (A15 yalnızca başarılı yanıtı deniyordu). A17 ve A18 eklendi; dönen JSON'daki `hata` mesajı da çıktıya yazılıyor. 71/71. README §9'daki sayı ve kapsam güncellendi. | `tests/uc_durum_testleri.py`, `README.md` | `6f92172` |
| 41 | 10.12: **Hekim API'si teste alındı.** `GET /api/veterinerler?uzmanlik=cerrahi` filtresi (büyük/küçük harf fark etmeden yalnızca cerrahi uzmanlığı olan hekimler, A19) ve olmayan hekim için `GET /api/veterinerler/999` → 404 (A20) eklendi. 73/73. README §9 güncellendi. | `tests/uc_durum_testleri.py`, `README.md` | `0157096` |
| 42 | 10.12: **Genel kontrol, iki arayüz hatası.** (1) Randevu formunda gün veya hizmet hızlı değiştirilince önceki `/api/veterinerler/uygun` isteği geç dönerse yeni günün saatlerinin üstüne yazıyordu (ilk isteği yapay olarak geciktiren bir tarayıcı testiyle görüldü: 7 boş saat varken "boş saat yok" yazıyordu). Artık yeni istek gitmeden önceki `abort()` ediliyor. (2) Admin raporundaki hizmet tablosu 08.12'de iki sütun eklenince 390px'te yana taşıyordu; hekim tablosu gibi `yigin-tablo` yapıldı. Ayrıca §1'deki ister tablosunda kod değiştikçe kayan satır numaraları düzeltildi. | `Views/Randevu/Form.cshtml`, `Areas/Admin/Views/Rapor/Index.cshtml`, `wwwroot/css/site.css`, `docs/GELISTIRME_NOTLARI.md` | `283ccff`, `c699c22`, `f29d70d` |
| 43 | 10.12: **Beş düzeltme, her biri ayrı commit.** (1) Hekimden çıkarılan hizmetin ileri tarihli bekleyen/onaylı randevusu varsa güncelleme engelleniyor, uyarıda hizmet adı ve sayı var (D2e, D2f). (2) Klinik saatlerinde kapatılan gün ya da daraltılan saat ileri tarihli bir randevuyu dışarıda bırakıyorsa kayıt engelleniyor (D2g–D2i). (3) `AsiKaydiController.Sil` artık servisin sonucuna bakıyor; yönetim panelindeki hayvan/hizmet sayıları controller'dan `OzetServisi`'ne taşındı (controller'da `DbContext` kalmadı). (4) MCP `randevu_olustur`: aynı adlı birden fazla hayvan varsa ilkini seçmek yerine türleriyle listeleyip soruyor, yeni `tur` parametresi (H1, H2); `RandevularApiController` sınıf yorumundaki eski CSRF notu düzeltildi. (5) `docs/veritabani-olusturma.sql` `dotnet ef migrations script` ile yeniden üretildi (ikinci migration da içinde; boş veritabanında çalıştırılıp şema karşılaştırıldı, aynı), README §4'e iki migration'ın tablosu eklendi. 80/80. | `Services/VeterinerServisi.cs`, `Services/KlinikServisi.cs`, `Controllers/AsiKaydiController.cs`, `Areas/Admin/Controllers/PanelController.cs`, `Services/OzetServisi.cs`, `Mcp/KlinikAraclari.cs`, `docs/veritabani-olusturma.sql`, `README.md` | `5486aa0`, `9d0691f`, `e16eec4`, `5a97356` |
| 44 | 12.12: **Hayvan API'si teste alındı.** `GET /api/evcil-hayvanlar` yalnızca giriş yapanın hayvanlarını döndürüyor mu (A21, veritabanındaki sahiplikle karşılaştırılıyor), kendi hayvanının aşı takvimi 200 (A22), başkasının hayvanınınki 404 mü (A23, IDOR). Yeni testler betiğin başında çalıştığı için `sql` / `sql_deger` yardımcıları dosyanın başına alındı. 83/83, iki kez üst üste. README §9 güncellendi. | `tests/uc_durum_testleri.py`, `README.md` | `0f771eb` |
| 45 | 12.12: **Proje taraması, yedi iyileştirme (her biri ayrı commit).** (1) Tamamlanmış randevu admin tarafından kalıcı silinemiyor; muayene notu cascade ile gidiyor ve geçmiş ciro değişiyordu (D6b). (2) Aktif hekim en az bir hizmet vermeli (D2j). (3) `AsiServisi`'nde `BekleyenDozlar`'ın açıklaması yanlış metodun üstündeydi, yerine taşındı. (4) Aşı tarihi hayvanın doğumundan önce olamaz (F0); (5) doğum tarihi de ilk aşının ilerisine alınamaz (F0b). (6) **XSS:** aşı ve uzmanlık silme onayında ad `confirm('…')` dizesine yalnızca HTML kodlanarak yazılıyordu; tarayıcı `&#x27;`'i tırnağa çevirdiği için `Kuduz');alert(1);//` adlı bir aşı kaydı, detay sayfasında silme düğmesine basan hekim/admin tarafında kod çalıştırabiliyordu. Artık `JavaScriptEncoder` (F8b; düzeltmeden önce test kaldı, sonra geçti). (7) Randevu en fazla 180 gün sonrasına (A24, A25). 90/90. | `Services/RandevuServisi.cs`, `Services/VeterinerServisi.cs`, `Services/AsiServisi.cs`, `Services/EvcilHayvanServisi.cs`, `Services/MusaitlikServisi.cs`, `Views/EvcilHayvan/Detay.cshtml`, `Areas/Admin/Views/Uzmanlik/Index.cshtml`, `*/_ViewImports.cshtml` | `764525e`, `cf8cdf5`, `91adfc5`, `3d2ce58`, `8280971`, `723dc5e`, `5d657c8` |
| 46 | 13.12: **İsterler ve MCP yeniden gözden geçirildi.** MCP sunucusu MCP Inspector komut satırıyla denendi: 6 araç listelendi ve çağrıldı. Çıkan düzeltmeler: (1) randevu yalnızca boş saat listesindeki 15 dakikalık adımlarda başlayabilir; formda zaten böyleydi ama API ve MCP 10:07 gibi bir saati kabul ediyordu (A13). (2) `asi_takvimi` geciken aşı varken yalnızca gecikeni söylüyordu, "bir sonraki aşı ne zaman" sorusu cevapsız kalıyordu; artık ikisi de yazılıyor (H5b). (3) Ödevdeki MCP maddeleri için kalıcı testler (H3-H9). (4) Etiketi olmayan form alanlarına ad verildi. (5) Profilde rol adı "Üye" yazılıyor. §1'deki kaymış satır numaraları düzeltildi. 98/98. | `Services/MusaitlikServisi.cs`, `Mcp/KlinikAraclari.cs`, `tests/uc_durum_testleri.py`, `Controllers/ProfilController.cs`, `Views/Home/Hekimler.cshtml`, `Views/Profil/Index.cshtml`, `Areas/Admin/Views/Klinik/Index.cshtml`, `Areas/Admin/Views/Veteriner/Detay.cshtml` | `89eb891`, `5b4492f`, `e44be20`, `c387eea`, `e2bdee0` |
| 47 | 14.12: **Hekim müsaitliği klinik saatleriyle karşılaştırılıyor.** Pazar (kapalı) gününe veya Cumartesi 16:00-18:00 gibi kliniğin kapalı olduğu saatlere aralık eklenebiliyordu; "eklendi" yazıyor ama o aralıktan hiç randevu alınamıyordu. Artık uyarı veriliyor (D2k, D2l). Kısmen taşan aralık eskisi gibi kabul ediliyor, çünkü boş saatler klinik saatleriyle kesişimden üretiliyor. 100/100. | `Services/VeterinerServisi.cs`, `tests/uc_durum_testleri.py`, `README.md` | `0391f51` |
| 48 | 16.12: **MCP anahtarının "son kullanım" zamanı dakikada en fazla bir kez yazılıyor.** Asistan her araç çağrısında anahtarı gönderiyor ve her seferinde veritabanına bir UPDATE gidiyordu; profilde zaten dakika hassasiyetinde gösterildiği için daha sık yazmak bir şey kazandırmıyordu (H8b). 101/101. | `Services/McpAnahtarServisi.cs`, `tests/uc_durum_testleri.py`, `README.md` | `53b0a64` |
| 49 | 17.12: **Son düzenleme.** Ana sayfadaki giriş sahnesinin köşesindeki "Fişler örnektir" notu, alt bilgideki "Web Programlama dersi projesi" yazısı ve "Geliştiriciler için REST API belgesi" bağlantısı kaldırıldı. API belgesi `/scalar` adresinden açılmaya devam ediyor (README §6). Teslim tarihi 18.12.2026 23:59 olarak düzeltildi. | `Views/Home/Index.cshtml`, `Views/Shared/_Layout.cshtml`, `wwwroot/css/giris-sahnesi.css` | `460f941` |
| 50 | 17.12: **Hayvan fotoğrafı kaldırıldı.** Ödevde isteğe bağlı olan fotoğraf yükleme projeden çıkarıldı: formdaki dosya alanı, kartlardaki/detaydaki/randevu formundaki görsel (yerine adın baş harfi), `/EvcilHayvan/Fotograf/{id}` action'ı ve `FotografServisi.cs`. `FotografDosyaAdi` sütunu `FotografKaldirildi` migration'ı ile silindi; `docs/veritabani-olusturma.sql` yeniden üretildi. Bilgisayardaki `Yuklemeler/hayvanlar` klasörü (depoya hiç girmemişti) silindi. | `Models/EvcilHayvan.cs`, `ViewModels/UyeVM.cs`, `Controllers/EvcilHayvanController.cs`, `Services/EvcilHayvanServisi.cs`, `Services/OzetServisi.cs`, `Program.cs`, `Views/*`, `wwwroot/css/site.css`, `Migrations/…FotografKaldirildi.cs`, `docs/veritabani-olusturma.sql` | `b783df5` |
| 51 | 17.12: **Arayüzde geliştiriciye yönelik yazılar kaldırıldı.** Ziyaretçi, üye, hekim ve admin olarak bütün sayfaların görünür metni tarandı. Hayvan detayındaki ve hizmet raporundaki "Kaynak: GET /api/..." satırları kaldırıldı (hangi API'nin kullanıldığı artık Razor yorumunda). Profil sayfası ve README `.vscode/mcp.json`'dan söz ediyordu ama dosya `.gitignore` yüzünden depoya girmemişti; içinde anahtar yok (VS Code anahtarı kendisi soruyor), depoya eklendi. README'deki 04, 05 ve 20 numaralı ekran görüntüleri yenilendi. | `Views/EvcilHayvan/Detay.cshtml`, `Areas/Admin/Views/Rapor/Index.cshtml`, `.gitignore`, `.vscode/mcp.json`, `docs/ekran-goruntuleri/` | `d66c2b2` |
| 52 | 17.12: **Örnek veri yenilendi.** Sunumda daha dolu görünsün diye hekim sayısı 3'ten 6'ya çıktı (Burak Şahin – cerrahi, Selin Aydın – dermatoloji/egzotik, Mert Yıldız – diş/bakım), üçüncü bir üye (Deniz Kara) eklendi. Hayvan adları değişti: Ayşe'nin Lokum (kedi) ve Kont (köpek), Mehmet'in Kehribar, Deniz'in Mango (muhabbet kuşu). Randevu/aşı/muayene notu üreten kod tek yerde: `DemoVerisi.OrnekKayitlariYazAsync` hem ilk kurulumda (`VeriTohumlayici`) hem `--demo-yenile` ile çağrılıyor; her durum (bekliyor, onaylı, tamamlanan, reddedilen, iptal) ve 5 muayene notu var. Yerel veritabanı silinip baştan kuruldu. Testlerdeki hayvan adları güncellendi. 101/101. | `Data/VeriTohumlayici.cs`, `Data/DemoVerisi.cs`, `Views/Home/Index.cshtml`, `Mcp/KlinikAraclari.cs`, `tests/uc_durum_testleri.py`, `README.md` | `026af84` |
| 53 | 17.12: **Teslim öncesi son tarama.** Uygulama Development modunda ve ayrıntılı logla çalıştırıldı. 10 örnek hesabın hepsiyle giriş denendi. Örnek veri SQL ile iş kurallarına göre kontrol edildi: hekim çakışması, müsaitlik ya da klinik saati dışı randevu, yanlış süre/ücret yok. REST API'nin 25 ucu doğru durum kodunu döndü, MCP'nin 6 aracı 4 rolle ve hatalı girdilerle denendi. Fotoğraftan kalan yazı ve yorumlar temizlendi: hayvan silme sayfası hâlâ "fotoğrafı silinecek" diyordu. Hiçbir yerde kullanılmayan `IVeterinerServisi.KullaniciIleGetirAsync` silindi. Uç durum testleri 101/101, tarayıcı senaryoları 156/156. | `Views/EvcilHayvan/Sil.cshtml`, `Services/VeterinerServisi.cs`, yorumlar, `README.md` | bu commit |
| 38 | 07.12: **Ders konuları (Hafta 9–11) projeyle karşılaştırıldı** (kullanıcı ders notlarını paylaştı). Konuların neredeyse tamamı zaten kullanılıyordu; eksik dört konu yerinde eklendi: hizmet raporuna ortalama ücret (`Average`) ve farklı hayvan sayısı (`Select(...).Distinct().Count()` → `COUNT(DISTINCT)`) — `7688b55`; hekim raporu sorgusu query syntax ile — `895171a`; MCP anahtarı aramasında `SingleOrDefaultAsync` (benzersiz hash), klinikte `SingleAsync` (tek klinik) — `5293a0f`. §1'e "Derste işlenen konular → projede nerede" tablosu, §4'e üç soru-cevap eklendi; plan maddesi 9 kapandı. Uç durum testleri 66/66 (D4a yeni). | `Services/RaporServisi.cs`, `Dtos/*`, `Areas/Admin/Views/Rapor/Index.cshtml`, `Services/McpAnahtarServisi.cs`, `Services/KlinikServisi.cs`, `README.md` | `7688b55`, `895171a`, `5293a0f` |
| 37 | 06.12: **Üç iş kuralı** (her biri ayrı commit). (1) İleri tarihli bekleyen/onaylı randevusu olan hekim pasif yapılamıyor, uyarıda randevu sayısı yazıyor (`VeterinerServisi.GuncelleAsync`) — `61fe470`. (2) Aşı kaydına `EkleyenKullaniciId` eklendi (migration `AsiKaydiEkleyen`, ekleyen hesap silinirse `SetNull`); mevcut kayıtlar boş = klinik kaydı. Üye yalnızca kendi eklediği kaydı düzenleyip silebiliyor, diğerlerinde düğme yerine "Klinik kaydı" yazıyor, adresten zorlanırsa 404; hekim ve admin hepsini yönetiyor (`AsiServisi.YonetebilirMi`, `YonetilebilirGetirAsync`) — `fc2604b`. (3) İçinde ileri tarihli bekleyen/onaylı randevu kalan müsaitlik aralığı silinemiyor (`VeterinerServisi.MusaitlikSilAsync`); önceden controller hata olsa da "silindi" yazıyordu, o da düzeltildi — `b65a235`. Uç durum testleri 65/65 (D2b–D2d, F1–F9 yeni), uçtan uca deneme 159/159, `--demo-yenile` kopya veritabanında, iki migration boş veritabanında denendi. README §8'e kural tablosu, §4'e üç soru-cevap eklendi. | `Services/VeterinerServisi.cs`, `Services/AsiServisi.cs`, `Models/AsiKaydi.cs`, `Migrations/*AsiKaydiEkleyen*`, `Controllers/AsiKaydiController.cs`, `Views/EvcilHayvan/Detay.cshtml`, `tests/uc_durum_testleri.py` | `61fe470`, `fc2604b`, `b65a235` |
| 36 | 06.12: **Red nedeni zorunlu, REST'te randevu oluşturma CSRF token'ı istiyor** (kullanıcı kararı). Red nedeni sahibin randevu detayında gösterildiği için boş bırakılamıyor; kural servis katmanında (`RandevuServisi.DurumDegistirAsync`), hem hekim hem admin paneli aynı kuralı kullanıyor, formdaki alan da `required`. 300 karakter sınırı da artık serviste kontrol ediliyor (önceden yalnızca formdaki `maxlength` vardı). `POST /api/randevular` oturum çereziyle çalıştığı için MVC formları gibi `[ValidateAntiForgeryToken]` aldı; token `RequestVerificationToken` başlığıyla gönderiliyor, yoksa 400. README'deki örnek istek ve uç tablosu güncellendi. Uç durum testlerine iki madde eklendi (53/53). | `Services/RandevuServisi.cs`, `ViewModels/AdminVM.cs`, `Areas/*/Views/Randevu/Detay.cshtml`, `Controllers/Api/RandevularApiController.cs`, `README.md`, `tests/uc_durum_testleri.py` | `13dbc7e` |
| 35 | 06.12: **İş kuralı tutarlılığı ve düğme taraması.** Servis katmanı (müsaitlik, randevu durum makinesi, rapor, özet, silme kuralları) tek tek okundu. Tutarsızlık: hekim ve hizmet, randevu geçmişi varsa silinemiyordu (ciro raporu bozulmasın diye) ama hayvan silinince tamamlanmış randevuları ve muayene notları da cascade ile gidiyor, geçmiş aylardaki ciro düşüyordu. Artık tamamlanmış randevusu olan hayvan silinmiyor, mesajla anlatılıyor; silme onay sayfasındaki metin de buna göre düzeltildi. Ayrıca her rol için (ziyaretçi, üye, hekim, admin) gezilen her sayfadaki her bağlantı o rolle açıldı, masaüstü ve 390 px mobil genişlikte yatay taşma, boş bağlantı ve tipsiz düğme arandı; tek bulgu: girişsiz ziyaretçide logo `/Home/AnaSayfa`'ya gidip giriş sayfasına düşüyordu, artık `/`'a gidiyor. JS ile çalışan parçalar (ana sayfadaki boş saatler, randevu formunda gün şeridi/saat seçimi/özet, hekim tarih seçici, rapor formu, mobil menü) tarayıcıda denendi. | `Services/EvcilHayvanServisi.cs`, `Views/EvcilHayvan/Sil.cshtml`, `Views/Shared/_Layout.cshtml` | `9c4eaad` |
| 34 | 06.12: **Veritabanı yeniden başlayınca 500 hatası giderildi.** Uçtan uca deneme ve 51 uç durum testi yeniden çalıştırıldı, hepsi geçti; ama denemede PostgreSQL bağlantıları kesilince (ör. Docker kapatılıp açılınca) uygulamanın havuzdaki kopuk bağlantıları kullandığı ve ilk isteklerin 500 verdiği görüldü. `UseNpgsql(..., EnableRetryOnFailure)` ile EF artık birkaç kez yeniden deniyor. Bu ayar açıkken elle açılan transaction'lar bir yürütme stratejisi içinde olmak zorunda: `Data/YenidenDeneme.cs` eklendi; randevu oluşturma/değiştirme, hekim ekleme ve `--demo-yenile` bunun üzerinden çalışıyor. Hekim silme de transaction'a alındı (hekim kaydı silinip giriş hesabı silinemezse ikisi de kalıyor). Müsaitlik kontrolündeki iki koleksiyonlu sorguya `AsSplitQuery` eklendi, EF'in performans uyarısı kalktı. Denendi: bağlantılar kesildikten sonra ve konteyner yeniden başlatıldıktan sonra sayfalar 200; boş veritabanında kurulum + tohumlama; `--demo-yenile` (Pazar günü randevuları Pazartesi'ye yazıyor). | `Program.cs`, `Data/YenidenDeneme.cs`, `Services/RandevuServisi.cs`, `Services/VeterinerServisi.cs`, `Services/MusaitlikServisi.cs`, `Data/DemoVerisi.cs` | `9da145c` |
| 33 | 04.12: **Uçtan uca deneme ve iki düzeltme.** Veritabanının kopyası üzerinde, Development modunda, tarayıcıyla her rol (ziyaretçi, üye, hekim, admin) için bütün sayfalar gezildi ve formlar tek tek dolduruldu: kayıt, hayvan + fotoğraf, aşı, adım adım randevu, değiştirme/iptal, MCP anahtarı ve 6 araç, hekim onay/red/tamamlama/muayene notu, admin'de klinik, hizmet, uzmanlık, hekim (+ müsaitlik, pasif yapma, silme) ve randevu işlemleri, REST uçlarının durum kodları, başkasının kaydına id ile erişim. 156 adımın tamamı geçti. Bulunan hatalar: (1) formunda `Id` alanı olan bir POST 404 döndüğünde hata sayfası durum kodunu formdaki `Id`'den alıyordu (`HTTP/1.1 1`), tarayıcı yanıtı okuyamıyordu → `Durum([FromRoute] int id)`; (2) saati geçmiş ama hâlâ bekleyen randevuda "Değiştir" düğmesi görünüyordu, form açılınca uygun saatler 400 dönüyordu → düğme gizlendi, `Duzenle` GET detaya geri gönderiyor. Uç durum testlerine iki madde eklendi (51/51). | `Controllers/HomeController.cs`, `Controllers/RandevuController.cs`, `Views/Randevu/Detay.cshtml`, `tests/uc_durum_testleri.py` | `96654e2` |
| 32 | 04.12: **MCP Inspector arayüzü ekran görüntüleri** (plan maddesi 8). Inspector `npx` ile açıldı, `ayse@ornek.com` için Profil sayfasından anahtar üretildi, `/mcp`'ye `Authorization: Bearer` başlığıyla bağlanıldı; `asi_takvimi` (Boncuk) ve `randevu_olustur` (Pamuk, 11.12.2026 10:00 → #108, Bekliyor) arayüzden çağrıldı. Anahtar görüntülerde yok (başlık değeri ayarlar penceresinde, pencere kapatılıp görüntü alındı); denemelerde üretilen anahtarlar sonra iptal edildi. Not: Inspector 0.17.2'nin arayüz proxy'si Node.js 25'te bağlantıda çöküyor (`ERR_INVALID_STATE`), arayüz için güncel sürüm (2.x) kullanıldı; README'deki CLI komutları değişmedi | `README.md` §7.3, `docs/ekran-goruntuleri/21-mcp-inspector-asi-takvimi.png`, `22-mcp-inspector-randevu-olustur.png` | `888f8fd` |
| 31 | 04.12: **Gecikmiş aşılar görünür oldu.** Önceden sonraki doz tarihi geçmiş aşı hiçbir yerde görünmüyordu (yalnızca bugün ve sonrası listeleniyordu); demo verisindeki gecikmiş aşı fark edilmezdi. Kural tek yerde: `AsiServisi.BekleyenDozlar` — sonraki dozu olan ve aynı aşı daha sonra yeniden yapılmamış kayıtlar. Ana sayfa aşı çizelgesi, hayvan şeridi, hayvan kartı, detay sayfasındaki zaman çizelgesi (REST API), MCP `asi_takvimi` cevabı aynı kuralı kullanır; gecikmiş doz kırmızı ve "6 gün gecikti" yazısıyla, detay çizelgesinde "Bugün" çizgisinin üstünde gösterilir | `Services/AsiServisi.cs`, `Services/OzetServisi.cs`, `Views/Home/_UyeOzeti.cshtml`, `Views/Shared/_HayvanKarti.cshtml`, `Views/EvcilHayvan/Detay.cshtml`, `Mcp/KlinikAraclari.cs`, `wwwroot/css/site.css` | `4e14c71` |
| 30 | 04.12: **`dotnet run -- --demo-yenile`**. Örnek randevu, aşı ve muayene notlarını bugüne göre yeniden yazar: bugün 4 randevu (hafta içi Elif Kaya, Cumartesi Can Demir; Pazar ise ertesi güne yazar ve uyarır), dünden geriye en yakın 4 iş gününde tamamlanmış randevular + 3 muayene notu + 1 reddedilen, ileriki Salı/Çarşamba randevuları, Boncuk'ta 6 gün gecikmiş kuduz aşısı. Silme ve ekleme tek transaction içinde; örnek hekim/hayvan/hizmetten biri yoksa hiçbir şeye dokunmaz. Kullanıcılar kalır. Kayıtlar servis yerine doğrudan yazılır (geçmiş tarihli tamamlanmış randevu, "geçmişe randevu alınamaz" kuralına takılırdı). Asıl veritabanının kopyası (`CREATE DATABASE ... TEMPLATE`) üzerinde denendi; üye, hekim ve admin ana sayfaları dolu göründü, kopya sonra silindi. README §9'a "sunum sabahı" notu | `Data/DemoVerisi.cs` (yeni), `Program.cs`, `README.md` | `efbdcdc` |
| 29 | 04.12: **Uç durum testleri depoya alındı**. Şimdiye kadar yalnızca kendi bilgisayarımda duran test betiği `tests/uc_durum_testleri.py` oldu. Test günü sabit tarih yerine bugünden ~5 hafta sonraki Pazartesi hesaplanıyor (teslimden sonra da çalışsın diye); geçmiş tarih testi "dün" kullanıyor. Adres ve konteyner adı ortam değişkeniyle değiştirilebilir, hepsi geçmezse çıkış kodu 1. README §9'a çalıştırma adımları yazıldı. 49/49 geçti | `tests/uc_durum_testleri.py` (yeni), `README.md` | `8d264c5` |
| 28 | 04.12: **Hizmet raporuna hekime göre kırılım.** Yeni uç `GET /api/raporlar/hekim-ozeti` (Admin): her hekim için randevu, tamamlanan, toplam süre ve ciro. Hizmet raporuyla aynı filtre tek metotta (`SayilanRandevular`), tarih kontrolü iki uçta ortak (`TarihHatasi`). Rapor sayfası iki ucu `$.when` ile paralel çağırıp grafiğin altına "Hekimlere göre" tablosunu çizer (telefonda satırlar alt alta). Uç durum testleri güncellendi: "saati gelmemiş randevu tamamlanamaz" kuralı için test randevusu geçici olarak geçmişe taşınıp tamamlanıyor; hekim raporu, 401/403 ve sayfalama testleri eklendi — **49/49 geçti**. Yeni ekran görüntüsü `20-admin-hekim-raporu.png`; 14 ve 15 yenilendi | `Services/RaporServisi.cs`, `Controllers/Api/RaporlarApiController.cs`, `Dtos/ApiDtolari.cs`, `Dtos/DtoDonusturucu.cs`, `Areas/Admin/Views/Rapor/Index.cshtml`, `README.md`, `docs/ekran-goruntuleri/` | `f5cda31` |
| 27 | 04.12: **Randevu listelerine sayfalama.** Admin "Tüm randevular" ve üye "Randevularım" sayfa başına 10 kayıt gösterir (`?sayfa=2`). Veritabanından yalnızca o sayfa çekilir (`Skip/Take`, SQL'de OFFSET/LIMIT); önce `COUNT` ile toplam bulunur. Durum filtresi sayfalar arasında korunur. `?sayfa=999` son sayfayı, `?sayfa=-3` ilk sayfayı açar. Sıralama tarihe ek olarak Id'ye göre de yapılır, aynı saatteki iki randevu sayfa değiştirince yer değiştirmez. REST API ve MCP tüm listeyi döndürmeye devam eder (ikisi de aynı sorguyu kullanır). Hekim paneli zaten güne göre filtreli olduğu için sayfalanmadı. Sayfa boyutu geçici olarak 2 yapılıp 1/5…5/5 sayfalar, filtre + sayfa birlikte ve 390px telefon görünümü denendi | `Services/SayfaliListe.cs` (yeni), `Services/RandevuServisi.cs`, `Controllers/RandevuController.cs`, `Areas/Admin/Controllers/RandevuController.cs`, `Views/Randevu/Index.cshtml`, `Areas/Admin/Views/Randevu/Index.cshtml`, `Views/Shared/_Sayfalama.cshtml` (yeni), `wwwroot/css/site.css` | `bb52746` |
| 26 | 25.11: **Yazı tipi Plus Jakarta Sans oldu** (Instrument Serif + Hanken Grotesk ekranda ağır durdu; dört yazı tipini yan yana deneyip Plus Jakarta Sans'ta karar kıldım). Başlık, rakam ve gövde artık tek aile; fark kalınlıkla veriliyor (başlık 700, selam ve büyük rakamlar 800, gövde 400). Serif için ayarlanmış büyük punto ve harf aralıkları yeni yazıya göre küçültüldü. İki küçük düzeltme: (1) harf harf animasyonu bitince başlık düz metne döner, yoksa harfler ayrı kutuda kaldığı için kerning çalışmıyor ve "günler ," gibi boşluk açılıyordu; (2) sayaç rakamlarında her kutu hedef rakamın kendi genişliğinde, animasyon bitince düz metne dönüyor ("1 8 saat" gibi aralık kalmıyor). Eski yazı tipi dosyaları silindi | `wwwroot/fonts/plus-jakarta-sans-*.woff2`, `wwwroot/css/yazi-tipleri.css`, `wwwroot/css/site.css`, `wwwroot/css/giris-sahnesi.css`, `wwwroot/js/site.js`, `Views/Shared/_Layout.cshtml`, `Views/Shared/_GirisLayout.cshtml`, `README.md`, `docs/ekran-goruntuleri/` | `8cd80d3` |
| 25 | 25.11: **Yazı tipleri projeye alındı.** Instrument Serif ve Hanken Grotesk artık Google'dan değil `wwwroot/fonts` içinden yükleniyor; sunumda internet olmasa da sayfalar aynı görünür. Her yazı tipi için "latin" ve Türkçe harfleri içeren "latin-ext" parçası var, tarayıcı gerekmeyen parçayı indirmez. İki ana dosya önceden yükleniyor (preload), ilk açılışta yazı tipi atlaması olmuyor | `wwwroot/fonts/*.woff2`, `wwwroot/css/yazi-tipleri.css`, `Views/Shared/_Layout.cshtml`, `Views/Shared/_GirisLayout.cshtml`, `README.md` | `d04d596` |
| 24 | 25.11: **Steril tema ve yeni hareket dili** (koyu tema hazır bir şablon gibi duruyordu; klinik için steril, aydınlık bir görünüme geçtim; animasyonlar da çok basit kalmıştı). Önce üç yön, sonra seçilen yönün etkileşimli bir önizlemesi hazırlandı. Açık tema: soğuk beyaz zemin, saf beyaz yüzeyler, kenarlık yerine yumuşak gölge, lacivert-siyah ana buton, steril mavi seçim rengi, küçük pirinç vurgular. Başlık ve büyük rakamlar Instrument Serif, gövde Hanken Grotesk. Hareketler: sayfalar arası geçiş (View Transitions; üst bar yerinde kalır), hayvan kartının detay sayfasına büyüyerek dönüşmesi, selamın harf harf ve başlıkların kelime kelime bulanıktan netleşmesi, sayaç gibi dönen rakamlar, EKG çizgisi, ışık izleyen kart kenarı, 3D eğilen hayvan kartları, imlece çekilen düğmeler, menüde ve filtrede kayan gösterge, form gönderilirken dönen düğme, hatalı alanın sallanması, tamamlanan adımda çizilen tik, aşı çizgisinin kendini çizmesi, kaydırınca gelen paneller. Giriş sahnesi de açık renklere geçti. Kullanılmayan eski yazı tipi dosyaları silindi. Tüm sayfalar masaüstü ve 390px'te tarandı: taşma yok; 47/47 test geçti; ekran görüntüleri yenilendi | `wwwroot/css/site.css` (baştan; sınıf adları aynı, §13 hareket dili yeni), `wwwroot/js/site.js`, `wwwroot/css/giris-sahnesi.css`, `wwwroot/js/giris-sahnesi.js` (ışık renkleri), `Views/Shared/_Layout.cshtml`, `Views/Shared/_GirisLayout.cshtml`, `Views/Home/AnaSayfa.cshtml` (EKG), `Views/Shared/_HayvanKarti.cshtml`, `Views/EvcilHayvan/Detay.cshtml` (geçiş adları), `docs/ekran-goruntuleri/` | `8d8cd50` |
| 23 | 25.11: **Hekim paneli, admin paneli, rapor grafiği, mobil kontrol** (plan maddeleri 5, 6, 7, 10). Hekim randevu listesi varsayılan olarak bugünü gösterir; önceki/sonraki gün, takvimden tarih, "Bugün" ve "Tüm tarihler" geçişleri var, durum filtresi seçili günü korur. Durum filtresi ve randevu tablosu üç rolde ortak partial oldu (`_DurumFiltresi`, `_RandevuTablosu`); tablo telefonda bloklara dönüşür, satırın tamamı detaya gider. Admin paneli ana sayfadaki admin özetini kullanır (aynı kod, iki yer). Hizmet raporunda API'den gelen satırlarla çizilen yatay çubuk grafik (randevu sayısı ve ciro, kütüphanesiz). 403/404/500 sayfaları Türkçe ve yeni görünümde. Admin listeleri (hizmet, hekim, uzmanlık) ve klinik saatleri formu 390px'te taşmıyor. Kalan emojiler kaldırıldı, ücretler Türkçe biçimde (600,00 TL). Tüm sayfalar üç rolle masaüstü ve 390px'te tarandı: taşma ve konsol hatası yok; 47/47 uç durum testi geçti. README ekran görüntüleri yenilendi (giriş sahnesi ve hekim ana sayfası eklendi) | `Areas/Hekim/Controllers/RandevuController.cs`, `Areas/Hekim/Views/Randevu/Index.cshtml`, `Views/Shared/_DurumFiltresi.cshtml` (yeni), `Views/Shared/_RandevuTablosu.cshtml`, `Areas/Admin/Controllers/PanelController.cs`, `Areas/Admin/Views/Panel/Index.cshtml`, `Areas/Admin/Views/Rapor/Index.cshtml`, `Areas/Admin/Views/{Hizmet,Veteriner,Uzmanlik,Klinik}/Index.cshtml`, `Views/Shared/Error.cshtml`, `Views/Hesap/ErisimEngellendi.cshtml`, `Views/Home/Durum.cshtml`, `wwwroot/css/site.css` (§12), `README.md`, `docs/ekran-goruntuleri/` | `027b0ce` |
| 22 | 25.11: **Randevu alma adım adım** (plan maddesi 4). Açılır listeler yerine kartlar: 1) hayvan (fotoğraf/baş harf), 2) hizmet (süre ve ücretle), 3) önümüzdeki 14 günün şeridi (klinik kapalı günler pasif; daha ileri tarih için takvim alanı), 4) hekim başına boş saat ızgarası, sabah ve öğleden sonra ayrı. Sağda yapışkan canlı özet (hayvan, hizmet, gün, hekim ve saat, süre, ücret) ve gönder butonu; tamamlanan adımın numarası dolar. Form alan adları aynı kaldı (POST ve testler değişmedi). Alan hataları kendi adımının altında Türkçe; üstteki kutuda yalnızca sunucunun iş kuralı uyarıları | `Views/Randevu/Form.cshtml`, `ViewModels/UyeVM.cs` (`Hayvanlar`, `HizmetListesi`, Türkçe `Required` mesajları), `Controllers/RandevuController.cs`, `wwwroot/css/site.css` (§11) | `962b62e` |
| 21 | 25.11: **Ana sayfa = kişisel özet** (kullanıcıyla kararlaştırılan A+B). Ana sayfa artık liste sayfalarını tekrarlamıyor; giriş yapan kişinin rolüne göre "şu an ne önemli?" özetini gösteriyor. Üye: sıradaki randevu ve geri sayım, tüm hayvanların önümüzdeki 60 gündeki aşıları tek çizelgede, hayvan şeridi (aşısı yaklaşan safran halkalı), son muayene notu, hızlı randevu kartı (hizmet ve gün seçilince jQuery → `GET /api/veterinerler/uygun`; saate tıklayınca form o hizmet, gün, hekim ve saatle dolu açılır). Hekim: bugünün programı dikey saat çizelgesinde, dakikada bir ilerleyen "şu an" çizgisi, sıradaki hasta, onay bekleyenler. Admin: bugünkü randevu, onay bekleyen, bu ay ciro, aktif hekim; önümüzdeki 7 günün doluluğu (kütüphanesiz CSS çubuk grafik); yönetim kısayolları. Ana sayfa giriş ister; herkes girişten sonra buraya gelir. Sunum için bugüne ve sonraki iki güne 4 demo randevu API üzerinden eklendi | `Services/OzetServisi.cs` (yeni), `Controllers/HomeController.cs`, `ViewModels/AnaSayfaVM.cs`, `Views/Home/AnaSayfa.cshtml`, `Views/Home/_UyeOzeti.cshtml`, `Views/Home/_HekimOzeti.cshtml`, `Views/Home/_AdminOzeti.cshtml`, `Controllers/RandevuController.cs` (`Olustur` ön seçim parametreleri), `Controllers/HesapController.cs`, `Program.cs`, `wwwroot/css/site.css` (§10) | `8ca6823` |
| 20 | 25.11: **Giriş akışı ve sade ana sayfa**. Giriş sahnesindeki "Atla" kaldırıldı. Sahnenin son kartında iki kapı var: "Kliniğe gir" giriş sayfasını (giriş yapmışsa doğrudan ana sayfayı), "Üye ol" kayıt sayfasını açıyor; üye girişten sonra ana sayfaya, hekim ve admin kendi paneline gider. Üst bardaki "Giriş yap / Üye ol" kaldırıldı, üye ol bağlantısı giriş sayfasında; çıkıştan sonra giriş sayfası açılır. Ana sayfa göz yoruyordu: "Randevu nasıl işler" adımları, örnek asistan konuşması, çalışma saatleri ve adres bölümleri çıkarıldı (saatler ve adres alt bilgide zaten var), hizmetler tek satıra indi, açıklama paragrafları kısaldı, kaydırma animasyonu kaldırıldı. Giriş ve kayıt sayfaları yeni görünüme geçti. Sade kalsın ama tamamen durağan olmasın diye ana sayfaya sıralı hareketler eklendi: başlık satırlarının maskeden yükselmesi, boş saat çiplerinin tek tek gelmesi, kaydırınca satırların sırayla belirmesi, imleci izleyen ışık (ayrıntı: §4 "Animasyonları nasıl yaptın?") | `Views/Home/Index.cshtml`, `Views/Home/AnaSayfa.cshtml`, `Views/Shared/_Layout.cshtml`, `Views/Hesap/Giris.cshtml`, `Views/Hesap/Kayit.cshtml`, `Controllers/HesapController.cs`, `wwwroot/css/site.css`, `wwwroot/css/giris-sahnesi.css`, `wwwroot/js/site.js` | `eb5ab77`, `e75b990`, `1a3b756` |
| 19 | 25.11: **Üye ekranları.** Hayvan kartı yenilendi: fotoğraf yoksa adın baş harfi, yaş (1 yaşından küçükse ay), kilo, "sıradaki aşı" satırı (30 gün kala safran). Hayvan detayında kimlik şeridi; aşı takvimi API'den gelen yapılan ve planlı dozları tek zaman çizelgesinde, araya "Bugün" çizgisi koyarak gösterir. Aşı kayıtları tablosu dar ekranda alt alta satırlara dönüşür. Kilo Türkçe ondalıkla (4,2 kg). Liste sorgusu aşı kayıtlarını da yükler | `Views/Shared/_HayvanKarti.cshtml`, `Views/EvcilHayvan/Index.cshtml`, `Views/EvcilHayvan/Detay.cshtml`, `Services/EvcilHayvanServisi.cs` (`ListeleAsync` → `Include(AsiKayitlari)`), `wwwroot/css/site.css` (§9 İç sayfalar) | `ca01a93` |
| 18 | 20.11: **3D giriş sahnesi + koyu cam tema.** "/" adresinde Three.js ile dönen Shiba Inu modeli, kaydırmayla yaklaşan cam randevu fişleri, 3 aşamalı anlatım ve "Kliniğe gir" kartı; WebGL yoksa veya "hareketi azalt" açıksa durağan görünüm. Tüm site koyu tema, seçici cam efekti. Ana sayfa `Home/AnaSayfa`'ya taşındı | `Views/Home/Index.cshtml`, `Views/Shared/_GirisLayout.cshtml`, `wwwroot/js/giris-sahnesi.js`, `wwwroot/css/giris-sahnesi.css`, `wwwroot/lib/three/`, `wwwroot/models/`, `wwwroot/images/`, `wwwroot/css/site.css` | `966f14c`, `b30465a`, `216c77c` |
| 17 | 20.11: **Arayüz 1. gün.** Tasarım dili (renk ve yazı token'ları, Bootstrap teması), yeni üst bar (aktif sayfa çizgisi, mobilde sağdan açılan menü), veritabanından çalışma saatleri gösteren alt bilgi, yeni ana sayfa (canlı boş saatler fişi, hizmet/ücret listesi, hekimler, randevu adımları, asistan örneği, çalışma saatleri), kütüphanesiz kaydırma animasyonu | `wwwroot/css/site.css`, `wwwroot/js/site.js`, `wwwroot/fonts/`, `Views/Shared/_Layout.cshtml`, `Views/Home/Index.cshtml`, `ViewModels/AnaSayfaVM.cs`, `HomeController.Index` | `2453ee1`, `93d4770`, `f7a02a2` |

**Arayüz tasarım kararları (20.11)**
- *Fikir: "klinik randevu defteri".* Saat, tarih, süre ve ücretler eş genişlikli rakamlarla (JetBrains Mono) yazılır; alt alta hizalanır, defter gibi okunur.
  Başlıklar Bricolage Grotesque, metin Inter.
- *Renkler:* koyu petrol mürekkep `#13302F` (metin, koyu yüzeyler), hafif yeşile çalan kırık beyaz zemin `#F5F7F4`, adaçayı `#5E8C7B` (ikincil),
  tek vurgu rengi safran `#E9A23B` (yalnızca birincil buton, seçili saat, "bugün" işareti). Randevu durum renkleri vurgu renginden ayrı.
  Safran üstünde yazı beyaz değil koyu: beyaz yazı safran üstünde okunmuyor (kontrast yetersiz).
- *Neden yazı tipleri yerel?* `wwwroot/fonts` altında woff2 dosyaları. Sunumda internet olmayabilir; CDN'e bağlı olsaydı sayfa varsayılan
  fonta düşerdi. Türkçe harfler için "latin-ext" dosyası ayrı; tarayıcı yalnızca gerekeni indirir. Lisans: SIL Open Font License.
- *Bootstrap silinmedi:* ödevde teknoloji olarak isteniyor. Kendi renklerimizi Bootstrap'in CSS değişkenlerine (`--bs-body-color`, buton
  değişkenleri) bağladık; böylece henüz yenilenmeyen sayfalar da aynı renk ve fontu aldı.
- *Kart yalnızca gerçek nesnelerde:* hizmetler fiyat listesi gibi satır satır, hekimler sade sütunlar. Kart görünümü canlı "boş saatler fişi"
  ve hayvan kartı gibi tek başına bir nesne olan şeylerde.
- *Hata düzeltmesi:* üst bara buzlu cam efekti (`backdrop-filter`) verince mobil menü ekran yerine üst bara göre konumlandı ve sayfa
  yana taştı; efekt kaldırıldı, CSS'e not düşüldü.

**Güncelleme (25.11): steril tema** — koyu tema hazır bir şablon gibi duruyordu, açık temaya geçtim.
- *Neden değişti?* Koyu zemin + tek parlak vurgu + cam efekti + her yerde aynı yuvarlak kart, şu an çok sık görülen hazır bir görünüm.
  Kullanıcı "steril, aydınlık ama premium" istedi. Önce üç yön (muayene kartı, tenis topu, pati yastığı) sonra seçilen yön tek sayfada denendi.
- *Renkler:* zemin `#F5F7F8`, yüzey `#FFFFFF`, metin `#0E1C2A`, soluk metin `#66727D`, steril mavi `#2F6FA8` (seçim, odak, EKG),
  pirinç `#A9834B` (geri sayım, yaklaşan aşı). Ana buton lacivert-siyah. Durum renkleri açık zeminde AA kontrastlı yeniden seçildi.
- *Yazı:* Plus Jakarta Sans, tek aile (başlık 700, büyük rakamlar 800, gövde 400). İlk denemede Instrument Serif + Hanken Grotesk vardı; ekranda ağır durdu, aynı gün değiştirildi (adım 26).
  Rakamlar artık mono değil; gövde yazı tipinde `tabular-nums` ile hizalı. Yazı tipleri projenin içinde (`wwwroot/fonts`), internet gerekmez.
- *Kenarlık yerine gölge:* paneller ve kartlar çok yumuşak, iki katmanlı gölgeyle ayrılır; ince çizgi yalnızca tablo satırlarında.
- *Sınıf adları değişmedi:* `--safran`, `--adacayi` gibi eski token adları korunup yeni renklere bağlandı; görünümlerde (cshtml) neredeyse değişiklik yok.
- *Hata tekrarı:* üst barın buzlu camı yine barın kendisine verilince telefonda sayfa 390px yana taştı (20.11'deki hatanın aynısı);
  efekt yine `::before` katmanına taşındı, CSS'teki uyarı yorumu yenilendi.

**Güncelleme (20.11, ikinci tur): 3D giriş sahnesi + koyu cam tema**.
- *Koyu tema:* `<html data-bs-theme="dark">` ile Bootstrap'in kendi koyu modu açıldı; değişkenleri kendi token'larımıza bağladık
  (zemin `#0B1A1A`, yüzey `#12262A`, metin `#E6EFEC`, soluk metin `#9DB3AD`, vurgu yine tek renk: safran `#F0B24A`).
  Böylece formlar, tablolar, dropdown'lar tek tek yazmadan koyu geldi. Açık temaya özel sınıflar (`bg-white`, `table-light`,
  `bg-light text-dark`) sayfalardan temizlendi. Randevu durum rozetleri koyu zeminde okunacak şekilde yeniden renklendirildi (`.durum-*`).
- *Cam (glass) SEÇİCİ:* yalnızca üst bar, mobil menü, ana sayfadaki canlı boş saatler fişi ve giriş sahnesindeki fişler/kart.
  Formlar ve tablolar düz koyu yüzey: her şey cam olursa metin okunmaz ve efekt ucuzlar. Cam görünsün diye zeminde çok bulanık,
  sabit renk lekeleri var (`body::before`). Tarayıcı `backdrop-filter` desteklemiyorsa `@supports not` ile düz yarı opak yüzey.
- *Üst bardaki cam:* bulanıklık üst barın kendisine değil `::before` katmanına verildi (yukarıdaki offcanvas hatası tekrar olmasın).
- *Rotalar:* `/` artık giriş sahnesi (`HomeController.Index`, ayrı `_GirisLayout`), eski ana sayfa `Home/AnaSayfa`. Logo, giriş/çıkış
  sonrası yönlendirmeler ve hata sayfalarındaki "Ana sayfaya dön" bağlantıları `AnaSayfa`'ya gider.
  (25.11 güncellemesi: "Kliniğe gir" → giriş sayfası → ana sayfa; çıkıştan sonra giriş sayfası. Adım günlüğü satır 20.)
- *3D için kütüphane:* Three.js r170, `wwwroot/lib/three` (MIT). Model: Quaternius "Shiba Inu", CC0, `wwwroot/models/shiba-inu.glb`
  (0,85 MB, 1812 üçgen, Idle/Walk gibi animasyonlarla). Kaydırma için ek kütüphane yok (GSAP kullanılmadı).
- *Hata düzeltmesi:* .NET'in importmap Tag Helper'ı elle yazdığımız `<script type="importmap">`'in `type` özniteliğini siliyordu;
  `<!script>` ile o etiket için Tag Helper kapatıldı (`_GirisLayout.cshtml`).

**Karşılaşılan sorunlar ve çözümleri** (sunumda "zorlandığın yer neresiydi?" sorusuna)
- *Rapor sorgusu SQL'e çevrilemedi*: `GroupBy` içinde record constructor ve filtreli `Sum` EF Core'da çevrilemiyor.
  Önce anonim tipe koşullu `Sum` (`Sum(r => r.Durum == Tamamlandi ? r.Ucret : 0)`) ile projeksiyon, sonra bellekte DTO'ya dönüştürme.
- *Ondalık sayılar*: tr-TR'de ayırıcı virgül, tarayıcı nokta gönderiyor → kültürü kopyalayıp yalnız sayı ayırıcısını değiştirdik (`Program.cs:21`).
- *Area adı çakışması*: "Veteriner" area'sı `Models.Veteriner` ile çakıştı → "Hekim".
- *Tamamlanan randevu çakışması*: Test sırasında bulundu; tamamlanmış randevunun saatine yeni randevu alınabiliyordu. Düzeltildi.
- *Gelecekteki randevuyu tamamlama*: Kod incelemesinde bulundu; hekim yarınki randevuyu bugünden "Tamamlandı" yapabiliyordu. Artık `BaslangicZamani <= şimdi` şartı var.

**Uç durum testleri (adım 14'te, çalışan uygulamaya karşı, 47/47 geçti)**
Çakışma (farklı hayvan / uzun hizmet / uç uca 10:00–10:30 + 10:30), Pazar kapalı, öğle arası, bitişi müsaitlik dışına taşan saat,
klinik kapanışını aşan hizmet, geçmiş tarih, hekimin vermediği hizmet, başkasının hayvanı (404), Cumartesi çalışmayan hekim,
uygun saat listesinin dolu saatleri göstermesi; geçersiz durum geçişleri (onaylıyı tekrar onaylama, Bekliyor → Tamamlandı,
iptal edileni onaylama), başka hekimin onay/not denemesi (404), üyenin hekim paneline girmesi (engellendi), tamamlanmamışa not,
saati gelmemişi tamamlama, saati geçmiş bekleyeni onaylama, reddedilen saatin yeniden boşalması, düzenlemede kendisiyle çakışmama,
tamamlananı düzenleme/iptal, randevusu olan hizmet/hekimi silme (500 değil, anlaşılır mesaj), rapor (red/iptal sayılmaz,
ciro yalnız tamamlanan), ters tarih aralığı (400). MCP: 6 araç listelendi, çakışma nedeni döndü, başkasının hayvanı bulunamadı, anahtarsız 401.

---

## 4. Sunum Soru-Cevapları

**Sunum akışı (yaklaşık 10 dakika).** Sunumdan önce: Docker Desktop açık, `docker start veteriner-postgres`,
sunum sabahı bir kez `dotnet run -- --demo-yenile` (örnek veriler bugüne taşınır), sonra normal `dotnet run`.
Yazı tipleri ve kütüphaneler projede olduğu için internet gerekmez (yalnızca MCP Inspector için `npx` ilk seferde indirir).
1. `/` giriş sahnesi → "Kliniğe gir". Üye olarak gir (ayse@ornek.com): ana sayfa özeti, sıradaki randevu, aşılar.
2. Hayvanlarım → Lokum → aşı takvimi (REST API'den). Randevu al: hayvan, hizmet, gün, boş saat (API'den) → kaydet → "Bekliyor".
   Aynı saati tekrar almayı dene → çakışma mesajı (iş kuralı servis katmanında).
3. Adres çubuğunda başkasının randevu id'si → 404 (IDOR koruması).
4. Hekim olarak gir (elif.kaya@patiklinik.com): bugünün programı → randevuyu onayla. Saati gelmemiş randevuyu tamamlamayı dene → hata.
5. Admin olarak gir: panel sayıları, tüm randevular (filtre + sayfalama), hizmet ve hekim raporu (iki API ucu), hekim müsaitliği.
6. `/scalar`: REST API'yi tarayıcıdan dene (401/403 örneği: girişsiz rapor ucu).
7. Profil → MCP anahtarı üret → MCP Inspector ile `asi_takvimi` ve `randevu_olustur` çağrısı; oluşan randevu sitede görünür.
8. Kodda göster: `RandevuServisi.OlusturAsync` (MVC, API ve MCP aynı metodu çağırır), `ErisilebilirRandevular` (yetki filtresi),
   `RaporServisi` (LINQ GroupBy), `// ÖDEV x.y` yorumları.

**SABİS'e yüklenecek .txt (3 satır):**
```
G221210024
Veli Tunahan Topbaş
https://github.com/tunahntopbas/veteriner-klinigi
```

**S: Admin ve kullanıcılar için ayrı SQL tablosu var mı?**
Hayır. Tek kullanıcı tablosu `AspNetUsers` (sınıfı `Models/Kullanici.cs`, `IdentityUser`'dan türer). Roller `AspNetRoles`,
kim hangi rolde `AspNetUserRoles` ara tablosunda. Admin, hekim ve üye aynı tabloda; fark yalnızca rol. Hekime özel bilgiler
(unvan, uzmanlık, müsaitlik) ayrı `Veterinerler` tablosunda ve `KullaniciId` ile kullanıcıya bağlı (1:0..1).
Neden? Giriş, parola, kilitleme tek yerde olur; bir kişiye ikinci rol vermek tek satırdır; aynı e-posta iki tabloda olmaz.

**S: REST API nerede ve nasıl kullanılıyor?**
- *Nerede yazıldı:* `Controllers/Api/` — `[ApiController]` + `[Route("api/...")]`. Entity değil DTO döner (`Dtos/ApiDtolari.cs`).
- *Nerede tüketiliyor (site içinde):* jQuery `$.getJSON` ile 4 sayfa: Hekimlerimiz (`/api/veterinerler`), Randevu formu
  (`/api/veterinerler/uygun` → boş saat düğmeleri), Hayvan detayı (`/api/evcil-hayvanlar/{id}/asilar` → yaklaşan aşılar),
  Admin raporu (`/api/raporlar/hizmet-ozeti` ve `/api/raporlar/hekim-ozeti`).
- *Dışarıdan:* `/scalar` sayfasından denenebilir; Postman/curl ile de çağrılabilir.
- *Kimlik:* aynı giriş çerezi. Giriş yoksa 401, rol yetmiyorsa 403 (`Program.cs:82-101`, yönlendirme yerine durum kodu).

**S: LINQ nerede?**
`VeterinerlerApiController` uzmanlığa göre `Where(v => v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik)))`; `MusaitlikServisi` gün + hizmet + müsaitlik +
dolu randevu filtreleri; `AsiServisi.AsiTakvimiAsync` geçmiş/yaklaşan ayrımı ve sıralama; `RaporServisi` `GroupBy` + `Count` + `Sum`.

**S: MCP nedir, nerede tüketiliyor?**
MCP, AI asistanının uygulamadaki araçları çağırmasını sağlayan protokol. Bizim uygulama **sunucu** (`/mcp`), asistan **istemci**.
Tüketen taraf: MCP Inspector (testte kullandık, ekran görüntüsü 17), VS Code Copilot Agent modu (`.vscode/mcp.json`),
Claude Desktop (`mcp-remote` ile). Asistan, kullanıcının sorusuna göre hangi aracı çağıracağına araçların `[Description]`
metinlerine bakarak kendisi karar verir. Ücretli abonelik gerekmez; Inspector ücretsizdir.

**S: MCP'de başkasının verisini görmeyi nasıl engelliyorsun?**
Kullanıcı Profil sayfasında `vk_...` anahtarı üretir; veritabanında yalnız SHA-256 özeti tutulur. Asistan her istekte
`Authorization: Bearer vk_...` gönderir. `McpAnahtarKimlikDogrulama` anahtarın sahibini bulur ve isteği o kullanıcı yapıyormuş
gibi çalıştırır. Araçlar servise o kullanıcının `KullaniciBilgisi`'ni verir; servis sorguları `YetkiSorgulari` ile süzülür.
Anahtarsız istek 401. İptal edilen anahtar anında geçersiz.

**S: Hayvan fotoğrafı neden yok?**
Ödevde fotoğraf "isteğe bağlı" olarak geçiyor. İlk sürümde vardı (dosya diskte, `wwwroot` dışında, yetki kontrollü bir action ile
gösteriliyordu); teslimden önce kapsam dışı bırakıp kaldırdım. Sütunu yeni bir migration (`FotografKaldirildi`) siliyor; kartlarda
fotoğraf yerine hayvanın adının baş harfi gösteriliyor.

**S: DI yaşam döngüleri (Scoped / Singleton / Transient)?**
- `AddDbContext` → **Scoped**: her HTTP isteğine bir DbContext.
- Servisler → **Scoped**: DbContext'i kullandıkları için onunla aynı ömürde olmalılar. Singleton bir servis scoped DbContext'i
  tutsaydı farklı istekler aynı DbContext'i paylaşırdı (thread-safe değil, veri karışır); ASP.NET Core bunu açılışta hata olarak yakalar.
- Transient kullanmadık (her istendiğinde yeni nesne; hafif, durumsuz yardımcılar için).
Kayıtlar: `Program.cs:103-120`.

**S: Çakışmayı nasıl hesaplıyorsun?**
Yeni randevu `[yeniBas, yeniBit)`, `yeniBit = yeniBas + hizmet.SureDakika`. Aynı hekimin "dolu sayılan" (Bekliyor, Onaylandi,
Tamamlandi) her randevusu `[mevcutBas, mevcutBit)` için:
`yeniBas < mevcutBit && mevcutBas < yeniBit` → çakışma. Örnek: mevcut 10:00–10:30, yeni 10:15–10:45 → `10:15 < 10:30` ve
`10:00 < 10:45` → çakışır. Yeni 10:30–11:00 → `10:30 < 10:30` yanlış → çakışmaz (uç uca olabilir).
Sıralı kontroller (`MusaitlikServisi.RandevuUygunMuAsync`): geçmiş tarih mi → hizmet/hekim aktif mi, hekim bu hizmeti veriyor mu →
klinik o gün/saatte açık mı → hekimin müsaitlik aralığına başlangıç VE bitiş sığıyor mu → çakışma. Her biri Türkçe neden döner.
*Aynı anda iki istek?* `OlusturAsync` / `GuncelleAsync` transaction içinde iki kilit alır (`RandevuServisi.KilitleriAlAsync`):
`pg_advisory_xact_lock(0, veterinerId)` aynı hekime, `pg_advisory_xact_lock(1, evcilHayvanId)` aynı hayvana gelen eşzamanlı
istekleri sıraya sokar; ikinci istek birincinin kaydını görür ve "çakışıyor" cevabı alır. İlk sayı kilidin türüdür, böylece
"hekim 3" ile "hayvan 3" aynı kilit sayılmaz. Kilitler hep aynı sırayla alındığı için kilitlenme (deadlock) olmaz.
Ayrıca aynı hayvanın aynı saatte iki randevusu da olamaz (`MusaitlikServisi`, kontrol 6).
Reddedilen/iptal edilen randevu saati tekrar boşa çıkar.

**S: IDOR (adres çubuğunda id değiştirme) korumasını nasıl yaptın?**
Her sorgu önce `ErisilebilirHayvanlar(kb)` / `ErisilebilirRandevular(kb)` ile süzülür (`Services/YetkiSorgulari.cs`):
Admin hepsini, hekim yalnız kendi randevularını, üye yalnız kendi hayvanlarını/randevularını görür. Sonra `FirstOrDefault(id)`.
Başkasının kaydı süzgeçte elendiği için "yok" çıkar → **404**. 403 değil 404 dönmemizin nedeni: "böyle bir kayıt var ama sana
yasak" bilgisini de vermemek. Aynı kural MVC, REST ve MCP'de geçerli çünkü üçü de aynı servisi kullanıyor.

**S: Randevu durumları nasıl değişiyor?**
`Bekliyor → Onaylandi | Reddedildi | IptalEdildi`, `Onaylandi → Tamamlandi | IptalEdildi`. Diğer geçişler `GecisGecerliMi`
(`RandevuServisi.cs:316`) tarafından reddedilir. Onay/red/tamamla yalnız Admin veya randevunun kendi hekimi. Muayene notu yalnız
Tamamlandi randevuya ve yalnız kendi hekimi tarafından.

**S: Tamamlanmamış randevuya muayene notu girilebilir mi?**
Hayır, iki kat koruma var. (1) Not yalnızca "Tamamlandı" durumundaki randevuya ve yalnızca randevunun kendi hekimi tarafından
yazılır (`RandevuServisi.MuayeneNotuKaydetAsync`). (2) Bir randevu ancak saati geldiyse "Tamamlandı" yapılabilir:
`BaslangicZamani > şimdi` ise "Henüz saati gelmemiş randevu tamamlanamaz." hatası döner (`DurumDegistirAsync`, `// ÖDEV 3.4`).
Böylece yarınki randevuya bugünden not yazılamaz ve gerçekleşmemiş randevu ciroya girmez. Tersine, saati geçmiş ama hiç
onaylanmamış bir talep artık onaylanamaz; yalnızca reddedilebilir.

**S: "Şimdi" hangi saate göre?**
Sunucunun yerel saatine (`DateTime.Now`). Klinik saati = sunucu yerel saati (Europe/Istanbul) kabul edildi; veritabanı sütunları
da saat dilimsiz (`timestamp without time zone`). Uygulama UTC'de çalışan bir sunucuya taşınırsa saatler 3 saat kayar; o durumda
`TimeZoneInfo.ConvertTime(DateTime.UtcNow, "Europe/Istanbul")` kullanılmalı. Tek klinik ve yerel çalıştırma için şu hâli yeterli.

**S: Sayfalar arası geçişi nasıl yaptın? Bu bir tek sayfalık uygulama (SPA) mı?**
Hayır, her sayfa sunucudan normal açılıyor (MVC). Geçişi tarayıcının View Transitions özelliği yapıyor: CSS'te
`@view-transition { navigation: auto; }` yazınca tarayıcı eski sayfanın görüntüsünü alır, yenisini açar ve ikisi arasında animasyon oynatır.
Üst bara `view-transition-name: ust-bar` verdiğimiz için o yerinde kalıyor, yalnızca içerik kayıyor. Hayvan kartındaki görsel ile detay
sayfasındaki büyük görsele aynı ad (`hayvan-gorsel-{id}`) verildi; tarayıcı bunu "aynı nesne" sayıp kartı detaya büyüterek taşıyor.
Desteklemeyen tarayıcıda normal sayfa açılır, hiçbir şey bozulmaz.

**S: Sayaç gibi dönen rakamlar nasıl çalışıyor?**
`site.js` sayının her rakamını 0–9 arası rakamlardan oluşan dikey bir sütuna çeviriyor; sütunun yalnızca bir satırı görünüyor
(`overflow: hidden`). Sütun `translateY` ile hedef rakama kaydırılıyor, hareketi CSS `transition` yapıyor. Ekran okuyucu için
asıl metin `aria-label` ile korunuyor.

**S: Animasyonları nasıl yaptın? Kütüphane kullandın mı?**
İki ayrı yer var. Giriş sahnesi (`/`) Three.js kullanır (aşağıdaki soru). Ana sayfadaki animasyonlarda kütüphane yok. `wwwroot/js/site.js` içinde tarayıcının kendi `IntersectionObserver` API'si var: `belir` sınıflı bölümler ekrana
girince tarayıcı bir kez haber verir, biz de `gorundu` sınıfını ekleriz. Hareketin kendisi CSS'te (`transition`), `site.css` 8. bölüm.
Kaydırma olayını her pikselde dinlemediğimiz için sayfa yorulmaz. Ana sayfada (25.11) her şey aynı anda
oynamaz; hareketler sırayla ve bir kez olur:
- *Açılış:* başlığın iki satırı kendi maskelerinin (`overflow: hidden`) altından yükselir, metin ve butonlar arkasından gelir, fiş yerine oturur.
- *Canlı veri:* boş saat çipleri API cevabı gelince 40 ms arayla tek tek belirir (`animation-delay: calc(var(--i) * 40ms)`); yeşil "canlı" nokta 3 saniyede bir yavaşça nabız atar.
- *Kaydırma:* bölüm ekrana girince önce başlık, sonra satırlar 55 ms arayla gelir. Sıra numarasını (`--i`) `site.js` verir, gecikmeyi CSS hesaplar.
- *Fare:* cam fişte ve asistan şeridinde imleci izleyen hafif safran ışık (`--mx`, `--my` + `radial-gradient`); hizmet satırında solda uzayan safran çizgi.
Hepsi yalnızca `transform` ve `opacity` ile (tarayıcı bunları GPU'da çizer, sayfa takılmaz). Güvenlik ağları:
1. Başlangıç stili yalnızca `<html class="js">` varken uygulanır; JavaScript kapalıysa hiçbir içerik soluk kalmaz.
2. Gözlemci yoksa `site.js` her şeye hemen `gorundu` ekler; içerik hiçbir durumda saydam kalmaz.
3. İşletim sisteminde "hareketi azalt" açıksa (`prefers-reduced-motion`) tüm animasyonlar kapanır.

**S: 3D sahneyi nasıl yaptın? Model nereden, lisansı ne?**
- *Model:* "Shiba Inu", Quaternius'un alçak poligonlu hayvan paketinden; poly.pizza üzerinden indirildi
  (https://poly.pizza/m/y4wdQpg767). Lisansı **CC0 1.0**: kamu malı, atıf zorunlu değil ama README'de belirttik.
  Dosya `wwwroot/models/shiba-inu.glb` (glTF ikili biçimi: geometri + malzeme + iskelet animasyonları tek dosyada).
- *Çizim:* Three.js (`wwwroot/lib/three`, CDN değil → internet gerekmez). `GLTFLoader` modeli yükler; `AnimationMixer` modeldeki
  hazır animasyonları oynatır (aşamaya göre Idle → Walk → Idle_2_HeadLow → Idle_2, `crossFadeTo` ile yumuşak geçiş).
  Işık klasik 3 nokta: ana ışık (gölge düşürür), dolgu ışığı, arkadan adaçayı ve safran renkli kenar ışıkları. Zemin yalnızca gölgeyi
  gösteren saydam bir düzlem (`ShadowMaterial`).
- *Kaydırma:* sayfa 500vh uzunluğunda; sahne `position: sticky` ile ekrana yapışık kalır. JS kaydırma konumunu 0–1 arası bir
  ilerleme sayısına çevirir; her karede gösterilen değer hedefe yumuşakça yaklaşır (lerp). Bu TEK sayı hem Three.js kamerasını
  (yörünge yarıçapı, yükseklik, açı), modelin dönüşünü, ışık şiddetini hem de CSS'teki cam fişleri (`--ilerleme` değişkeni) yönetir.
- *Cam fişler:* düz HTML. CSS 3D: kapsayıcıda `perspective: 900px`, her fişin `translate3d(x, y, z)` değeri var; `--kamera`
  ilerledikçe her fişin z değerine eklenir, yani fişler bize doğru gelip kameranın "içinden" geçer. Opaklık
  `min(uzaktan açılma, yakında kaybolma)` formülüyle CSS'te hesaplanır (`wwwroot/css/giris-sahnesi.css`, yorumlarda ayrıntı).
- *Performans:* piksel oranı en fazla 2 (mobilde 1,5); sekme arka plandayken (`visibilitychange`) ve sahne ekrandan çıkınca
  (`IntersectionObserver`) çizim durur; sayfadan çıkarken GPU kaynakları `dispose` edilir. Mobilde fiş sayısı 8'den 4'e iner.
- *Yedek:* Tarayıcı WebGL çizemiyorsa veya "hareketi azalt" açıksa 3D hiç başlamaz; modelden önceden alınmış bir görüntü, üç cümle ve
  "Kliniğe gir" kartı normal sayfa gibi alt alta görünür. Model yüklenemezse ya da JS hata verirse de aynı görünüme düşer.
  "Kliniğe gir" sıradan bir bağlantı olduğu için her durumda çalışır.

**S: Ana sayfa neden herkese farklı? Veriyi nereden alıyor?**
Liste sayfaları zaten var (Hayvanlarım, Randevularım, Hekim paneli, Admin paneli); ana sayfa onları tekrar etmek yerine
"şu an benim için ne önemli?" sorusunu cevaplar. `HomeController.AnaSayfa` kullanıcının rolüne bakar ve `OzetServisi`nin
üç metodundan birini çağırır (`UyeOzetiAsync`, `HekimOzetiAsync`, `AdminOzetiAsync`); görünüm de rolüne göre üç partial'dan
birini çizer. Üye ve hekim sorguları `YetkiSorgulari` filtreleriyle yazıldı, yani başkasının randevusu ya da hayvanı bu
özetlere de giremez. Admin grafiğindeki 7 günlük sayılar veritabanında `GroupBy(r => r.BaslangicZamani.Date)` ile
hesaplanır, randevusuz günler 0 olarak doldurulur. Hızlı randevu kartı ise ödevdeki REST API'yi jQuery ile kullanır.

**S: Hekimin çizelgesindeki bloklar nasıl yerleşiyor?**
Çizelge kutusu açılıştan kapanışa %0–%100 yüksekliktir. Bir randevunun üst kenarı
`(başlangıç dakikası − açılış dakikası) / (kapanış − açılış) × 100` yüzdesine, yüksekliği de süresinin aynı orandaki
karşılığına konur (sunucuda Razor hesaplar). "Şu an" çizgisi aynı formülle tarayıcıda dakikada bir yeniden konumlanır;
saati geçmiş randevular soluklaşır.

**S: Üst barda giriş bağlantısı yok; ziyaretçi nasıl giriş yapıyor?**
Üç yol var: `/` sahnesinin sonundaki "Kliniğe gir" (yanında "Üye ol"), ana sayfadaki "Randevu al" ve korumalı herhangi bir sayfa. Korumalı sayfalarda
`[Authorize]` giriş yapılmamışsa kullanıcıyı `/Hesap/Giris?DonusAdresi=...` adresine yollar, girişten sonra o sayfaya döner
(`Url.IsLocalUrl` ile yalnızca site içi adres kabul edilir, open redirect yok). Üye ol bağlantısı giriş sayfasında.

**S: Hayvan detayındaki aşı zaman çizelgesi nasıl oluşuyor?**
Sayfa açılınca jQuery `GET /api/evcil-hayvanlar/{id}/asilar` çağırır. API iki liste döner: `gecmis` (yapılan dozlar)
ve `yaklasan` (sonraki doz tarihi bugün veya sonrası). JS ikisini tek diziye koyup tarihe göre sıralar; ISO tarih
(`2026-12-07`) metin olarak karşılaştırıldığında da doğru sıralandığı için ek tarih kütüphanesi gerekmez. İlk planlı
dozdan hemen önce "Bugün" satırı eklenir. 30 gün ve daha az kalan doz safran renkte. API'den gelen metin `guvenli()` ile
HTML'den arındırılarak yazılır (XSS'e karşı). Aynı API'yi MCP'deki `asi_takvimi` aracı da kullanır, yani web ve yapay
zekâ asistanı aynı kuralla çalışır.

**S: Telefonda tablolar nasıl görünüyor?**
Aşı kayıtları tablosu 576px'ten dar ekranda `.yigin-tablo` sınıfıyla satır satır bloklara dönüşür: başlık satırı
gizlenir, her hücrenin etiketi HTML'deki `data-etiket` özniteliğinden CSS `::before { content: attr(data-etiket) }` ile
yazılır. JS yok, yatay kaydırma yok.

**S: Ana sayfadaki boş saatler nereden geliyor?**
Sayfa açılınca jQuery `GET /api/veterinerler/uygun?hizmetId=1&tarih=...` çağırır (REST API'nin sitedeki bir tüketim yeri daha).
Hangi gün gösterileceği sunucuda, veritabanındaki çalışma saatlerinden hesaplanır: bugün açıksa ve kapanışa muayene süresi kadar
zaman varsa bugün, değilse sonraki açık gün. Saatleri hesaplayan servis, randevu formu ve MCP `uygun_saatler` aracıyla aynı.

**S: Hizmetin fiyatı değişirse eski randevular ne olur?**
Değişmez. Randevu oluşurken süre ve ücret randevu satırına kopyalanır (`RandevuServisi.cs:116-117`). Rapordaki ciro da bu kopyadan hesaplanır.

**S: Rapor sayfasındaki grafiği nasıl çizdin?**
Kütüphane kullanmadım. Sayfa jQuery ile `GET /api/raporlar/hizmet-ozeti` çağırıyor; gelen her hizmet için iki çubuk çiziliyor
(randevu sayısı ve ciro). Çubuğun uzunluğu, o değerin en büyük değere oranı; bu oran CSS değişkeni olarak (`--oran`) yazılıyor,
genişliği CSS hesaplıyor. Tablo ve grafik aynı veriden geliyor, tarih aralığı değişince ikisi birlikte yenileniyor.

**S: Hekim paneli neden bugünü gösteriyor?**
Hekimin her sabah ilk sorusu "bugün kim var?". Liste varsayılan olarak bugünün randevularını saat sırasıyla verir; başka gün için
önceki/sonraki ya da takvim, geçmişin tamamı için "Tüm tarihler" var. Filtre GET parametreleriyle çalışır (`?tarih=2026-11-26&durum=Bekliyor`),
bu yüzden adres paylaşılabilir ve geri tuşu doğru çalışır. Yetki sorgusu değişmedi: hekim yine yalnızca kendi randevularını görür.

**S: Validation nasıl çalışıyor?**
ViewModel'de `[Required]`, `[Range]`, `[StringLength]`, `[EmailAddress]`, `[Compare]`. Tag Helper'lar bunları `data-val-*`
özniteliklerine çevirir, jquery.validate tarayıcıda kontrol eder. Sunucuda her POST `ModelState.IsValid` kontrol eder
(JavaScript kapatılsa bile). İş kuralı hataları (çakışma vb.) `ModelState.AddModelError` ile aynı formda gösterilir.
REST'te `[ApiController]` geçersiz gövdede otomatik 400 döner.

**S: Veritabanı parolası nerede?**
Depoda değil. Docker için `.env` (gitignore'da), uygulama için `dotnet user-secrets` (kullanıcının bilgisayarında, proje klasörü dışında).
`appsettings.json`'da bağlantı dizesi yok.

**S: Docker'da PostgreSQL kullanmanın farkı?**
Uygulama açısından fark yok; aynı PostgreSQL. Docker kurulumu tek komutla (`docker compose up -d`) yapar, bilgisayara kalıcı servis
kurmaz, silmesi kolay ve hocanın bilgisayarında da aynı sürümle çalışır. Veriler `veteriner-veri` volume'ünde kalıcıdır.

**S: Sayfalama nasıl çalışıyor, neden tüm listeyi çekip bölmüyorsun?**
`Services/SayfaliListe.cs`. Önce `CountAsync()` ile toplam sayı, sonra `Skip((sayfa-1)*10).Take(10)` ile yalnızca o sayfa
veritabanından okunur; EF Core bunu SQL'de `OFFSET 10 LIMIT 10` yapar. Tüm listeyi çekip bellekte bölseydik binlerce randevuda
her sayfa açılışında hepsi okunurdu. Sıralama tarih + Id'ye göre; sıra sabit olmazsa aynı kayıt iki sayfada görünebilirdi.
Yanlış sayfa numarası (`?sayfa=999`, `-3`, `abc`) hata vermez, en yakın geçerli sayfa açılır.

**S: Hekime göre rapor ne gösteriyor?**
`RaporServisi.HekimOzetiAsync` → `GET /api/raporlar/hekim-ozeti`. Hizmet raporuyla aynı filtre (`SayilanRandevular`: tarih
aralığı, red/iptal hariç), farkı `GroupBy(r => new { r.VeterinerId, r.Veteriner.AdSoyad })`. Her hekim için randevu, tamamlanan,
toplam süre (`Sum(SureDakika)`) ve ciro. Rapor sayfası iki ucu `$.when` ile aynı anda çağırır, ikisi de dönünce çizer.

**S: Randevusu olan bir hekimi pasif yaparsan ne olur?**
İleri tarihli bekleyen veya onaylı randevusu varsa pasif yapılamaz (`VeterinerServisi.GuncelleAsync`). Pasif hekim uygun hekim
listesinde görünmez, yeni randevu alamaz; o randevular sahipsiz kalırdı. Admin formda "… ileri tarihli 2 bekleyen/onaylı randevusu
var" uyarısını görür: önce bu randevuları iptal eder ya da reddeder, sonra pasif yapar. Geçmiş ve tamamlanmış randevular engel değil.
Test: `tests/uc_durum_testleri.py` D2b.

**S: Üye, hekimin girdiği aşı kaydını değiştirebilir mi?**
Hayır. `AsiKaydi.EkleyenKullaniciId` kaydı kimin girdiğini tutar (kayıt eklenirken servis doldurur, formdan gelmez). Üye yalnızca
kendi eklediği kaydı düzenleyip silebilir; hekim ve Admin erişebildikleri bütün kayıtları yönetir (`AsiServisi.YonetebilirMi`).
Alan sonradan eklendi (migration `AsiKaydiEkleyen`); önceki kayıtlarda boş, yani "klinik kaydı" sayılıyor. Hayvan detayında bu
kayıtlarda düğme yerine "Klinik kaydı" yazar; adresten `/AsiKaydi/Duzenle/{id}` açılırsa ya da POST atılırsa 404 döner (IDOR ile
aynı yaklaşım: yetkisi olmayan kayıt "yokmuş gibi"). Ekleyen hesap silinirse alan boşalır (`OnDelete(SetNull)`), kayıt kalır.
Test: F1–F9.

**S: Hekimin müsaitlik aralığını silersen o saatteki randevular ne olur?**
İçinde ileri tarihli bekleyen veya onaylı randevu kalan aralık silinemez (`VeterinerServisi.MusaitlikSilAsync`). Hekimin o günün
ileri randevuları çekilir, haftanın günü ve başlangıç saati aralığın içine düşenler sayılır; varsa "Pazartesi 13:00–17:00 aralığında
ileri tarihli 1 bekleyen/onaylı randevu var" uyarısı çıkar. Aksi hâlde randevu hekimin çalışmadığı bir saatte kalırdı. Boş aralık
silinir. Hekimi pasif yapma kuralıyla aynı mantık. Test: D2c, D2d.

**S: Hekimden bir hizmeti çıkarırsan ya da klinik saatlerini daraltırsan ileri randevular ne olur?**
İkisi de engellenir. `VeterinerServisi.GuncelleAsync` formdan gelmeyen (çıkarılan) hizmetleri bulur, o hekimin bu hizmetlerdeki ileri
tarihli bekleyen/onaylı randevularını sayar; varsa "Çıkarılan hizmet(ler) için (Genel Muayene) ileri tarihli 2 … randevu var" der.
`KlinikServisi.GuncelleAsync` yeni saatleri gün gün kurar, ileri randevuları belleğe alıp her birinin günü kapalı mı, başlangıcı
açılıştan önce ya da bitişi kapanıştan sonra mı diye bakar (gün ve saat karşılaştırması SQL'e çevrilemez). Müsaitlik silme ve
pasif yapma kurallarıyla aynı mantık: randevu, hekimin vermediği bir hizmette ya da kliniğin kapalı olduğu saatte kalmasın.
Test: D2e–D2i.

**S: MCP'de "Pamuk için randevu al" dendiğinde iki Pamuk varsa?**
`randevu_olustur` ilkini sessizce seçmez. "'Pamuk' adında 2 hayvan var" diyip her birini türü, ırkı ve doğum tarihiyle listeler;
asistan kullanıcıya hangisi olduğunu sorar ve aracı `tur: "Kedi"` ile yeniden çağırır. Test: H1, H2.

**S: Razor zaten HTML kodluyor; XSS nasıl olabiliyordu?**
Razor `@a.AsiAdi`'yı HTML için kodlar: `'` → `&#x27;`. Ama değer bir HTML özniteliğinin içindeki JavaScript dizesindeydi
(`onsubmit="return confirm('@a.AsiAdi kaydı silinsin mi?')"`). Tarayıcı özniteliği okurken `&#x27;`'i yeniden `'` yapar,
JavaScript de dizenin orada bittiğini sanar; `Kuduz');alert(1);//` adı kod çalıştırır. Çözüm bağlama uygun kodlama:
`JavaScriptEncoder.Default.Encode(...)` tırnağı `\u0027` yapar, dize bozulmaz. Test F8b sayfadaki onay metnine bakar.

**S: Tamamlanmış randevuyu neden admin bile silemiyor?**
Tamamlanan randevu hayvanın muayene geçmişidir: muayene notu ona bağlıdır (silinince cascade ile gider) ve ciroya girer.
Silinirse geçmiş raporlar sessizce değişir. Bekleyen, reddedilen, iptal edilen randevular kalıcı silinebilir. Hayvan silme kuralıyla aynı mantık.

**S: Query syntax mı, method syntax mı kullandın?**
İkisi de var, aynı SQL'e çevrilirler. Hizmet raporu method syntax: `.GroupBy(r => new { … }).Select(g => new { … })`. Hekim raporu
query syntax: `from r in … group r by new { … } into g select new { … }` (`RaporServisi.HekimOzetiAsync`). `group … into g` grubu
`g` adıyla devam ettirir; `select`'te `g.Key` ve `g.Count()`/`g.Sum()` kullanılır. Projenin geri kalanı method syntax, çünkü
`Include`, `AsNoTracking`, `ToListAsync` gibi metotların query syntax karşılığı yok.

**S: First ile Single farkı? Nerede hangisi?**
`First` ilk eşleşeni alır, fazlası varsa umursamaz; `Single` tam bir eşleşme ister, ikinci bir kayıt varsa istisna fırlatır.
`…OrDefault` hâlleri hiç eşleşme yoksa istisna yerine `null` döner (ama `SingleOrDefault` iki eşleşmede yine fırlatır).
MCP anahtarı hash'le bulunurken `SingleOrDefaultAsync` kullanılıyor: hash benzersiz indeksli, iki eşleşme bir veri hatası olur.
Klinik `SingleAsync` ile okunuyor: tek klinik kabulü (ödev 1.1). Diğer yerlerde (`Id` ile arama, "sıradaki randevu") `FirstOrDefault`.

**S: Raporda ortalama ve farklı hayvan sayısı nasıl hesaplanıyor?**
`g.Average(r => r.Ucret)` → SQL `AVG`, randevuya kopyalanan ücretlerin ortalaması (fiyat aralıkta değiştiyse liste fiyatından
farklı çıkar). `g.Select(r => r.EvcilHayvanId).Distinct().Count()` → `COUNT(DISTINCT "EvcilHayvanId")`: aynı hayvan aynı hizmeti
iki kez aldıysa bir kez sayılır. Toplam satırında bu iki sütun boş, çünkü hizmet satırları toplanarak bulunamaz.

---

## 5. Kalan Takvim ve Arayüz Planı

Teslim: **18.12.2026 23:59** (SABİS). Son değişiklik .txt yüklenmeden önce push edilir; yüklemeden sonra depoda değişiklik yapılmaz.
SABİS'e yalnızca 3 satırlık .txt yüklenir: numara, ad soyad, depo adresi.

"En az 10 farklı günde 10 commit" şartı için iş günlere bölünür, her gün yapılan iş o gün commit'lenir.
Commit tarihleri değiştirilmez.

**Sınırlar**
- Bootstrap 5 + jQuery temel olarak kalır (ödevde teknoloji olarak istenmiş). Ek kütüphane yalnızca giriş sahnesinde: Three.js (20.11'de kullanıcıyla kararlaştırıldı).
- Daha özenli görünüm ana sayfa ve üye ekranlarında olur. Admin ve hekim panelleri sade, okunaklı ve hızlı kalır.
- Backend (servisler, API, MCP) bu aşamada değişmez; değişirse uç durum testleri yeniden çalıştırılır.

**İş listesi** (sıra önerilir, gün sayısı esnek)

| # | İş | Not |
|---|---|---|
| 1 | Tasarım dili: renkler, yazı tipleri, boşluklar, buton/kart stilleri; yeni ana sayfa | `wwwroot/css/site.css` CSS değişkenleri, `_Layout.cshtml` |
| 2 | Ana sayfada kaydırınca beliren bölümler | `IntersectionObserver` + CSS geçişleri, kütüphanesiz; `prefers-reduced-motion` açıksa animasyon yok |
| 3 | Üye ekranları: hayvan kartları, aşı takvimi görünümü | `_HayvanKarti`, `EvcilHayvan/Detay` — **yapıldı (25.11)** |
| 4 | Randevu alma akışı: adım adım seçim (hayvan → hizmet → tarih → hekim/saat), boş saat ızgarası | `Randevu/Form.cshtml`; API çağrısı aynı kalır — **yapıldı (25.11)** |
| 5 | Hekim paneli: günlük görünüm, tarih filtresi | `Areas/Hekim` — **yapıldı (25.11)** |
| 6 | Admin paneli ve grafikli hizmet raporu | CSS çubukları seçildi — **yapıldı (25.11)** |
| 7 | Mobil uyum, form hata mesajlarının görünümü | Tüm sayfalar 390px'te tarandı — **yapıldı (25.11)** |
| 8 | MCP istemcisinden (Claude Desktop veya Inspector arayüzü) kendi ekran görüntüm | README §7 — **yapıldı (04.12)** |
| 9 | Derste yeni işlenen konular projeye uygun yerde gösterilir | §1 "Derste işlenen konular" tablosu (Hafta 9–11); eksik kalan `Average`, `Distinct`, query syntax ve `Single` eklendi — **yapıldı (07.12)** |
| 10 | Son ekran görüntüleri, README kontrolü, sunum provası | `docs/ekran-goruntuleri/`, §4 soru-cevaplar — ekran görüntüleri ve README **yapıldı (25.11, 04.12)**; sunum akışı §4'ün başında; depo temiz bir klasöre klonlanıp boş veritabanıyla denendi (migration ve örnek veriler kendiliğinden geldi) **(04.12)** |

İhtiyaç olursa ek işler: randevu listelerine sayfalama (**yapıldı, 04.12**), hizmet raporuna hekime göre kırılım (**yapıldı, 04.12**),
üyenin randevu detayında muayene notunu görmesi (zaten vardı: `_RandevuBilgileri` notu gösteriyor).

**Commit günleri (17.12 dahil):** 15 farklı gün (17.11, 19.11, 20.11, 25.11, 04.12, 06.12, 07.12, 08.12, 09.12, 10.12, 12.12, 13.12, 14.12, 16.12, 17.12). 10 gün şartı karşılandı.
