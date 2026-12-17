# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Proje** | Veteriner Kliniği Randevu ve Hasta Takip Sistemi (Pati Veteriner Kliniği) |
| **Öğrenci No** | G221210024 |
| **Ad Soyad** | Veli Tunahan Topbaş |
| **Ders Grubu** | 2. Öğretim A Grubu (2A) |
| **GitHub** | https://github.com/tunahntopbas/veteriner-klinigi |

---

## İçindekiler

1. [Proje Hakkında](#1-proje-hakkında)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Roller ve Yetkiler](#3-roller-ve-yetkiler)
4. [Veritabanı (ER Diyagramı)](#4-veritabanı-er-diyagramı)
5. [Ekran Görüntüleri](#5-ekran-görüntüleri)
6. [REST API](#6-rest-api)
7. [MCP Sunucusu (Yapay Zekâ Entegrasyonu)](#7-mcp-sunucusu-yapay-zekâ-entegrasyonu)
8. [Güvenlik ve Yetkilendirme](#8-güvenlik-ve-yetkilendirme)
9. [Kurulum ve Çalıştırma](#9-kurulum-ve-çalıştırma)
10. [Demo Hesapları](#10-demo-hesapları)
11. [Proje Yapısı](#11-proje-yapısı)
12. [Kullanılan Dış Kaynaklar ve Lisanslar](#12-kullanılan-dış-kaynaklar-ve-lisanslar)

---

## 1. Proje Hakkında

Bu proje, **ASP.NET Core MVC (.NET 10)** ile geliştirilmiş bir veteriner kliniği randevu ve hasta takip sistemidir.
Tek bir klinik ("Pati Veteriner Kliniği") için tasarlanmıştır.

**Klinik tarafı (Admin)**
- Klinik bilgileri ve haftalık **çalışma saatleri** tanımlanır.
- **Hizmetler** süre (dakika) ve ücretleriyle tanımlanır (genel muayene, aşı, kısırlaştırma, diş temizliği...).
- **Veteriner hekimler** giriş hesaplarıyla birlikte oluşturulur; her hekimin **uzmanlık alanları**, **verebildiği hizmetler**
  ve **müsaitlik aralıkları** (örn. Pazartesi 09:00–12:00) belirlenir.
- Tüm randevular (sayfa başına 10, durum filtresiyle) listelenir, onaylanır / reddedilir; hizmet bazında **randevu sayısı ve ciro raporu**,
  ayrıca hekime göre kırılım (randevu, tamamlanan, toplam süre, ciro) alınır.

**Hayvan sahibi tarafı (Üye)**
- Üye olur, birden fazla **evcil hayvan** kaydeder (tür, ırk, doğum tarihi, kilo). Ödevde isteğe bağlı olan fotoğraf yükleme projeden çıkarıldı.
- Her hayvanın **aşı kayıtlarını** (aşı adı, yapıldığı tarih, sonraki doz) tutar; yaklaşan aşıları görür.
- Hayvanı, hizmeti ve **o gün o hizmet için boş olan hekimi/saati** seçerek **randevu alır**.
  Sistem; klinik saatini, hekimin müsaitliğini ve hekimin diğer randevularını (hizmet süresiyle birlikte) kontrol eder,
  uygun değilse **nedenini söyleyerek uyarır**.
- Randevu **"Bekliyor"** durumunda oluşur; Admin veya ilgili hekim onaylar ya da reddeder.

**Veteriner hekim tarafı**
- Yalnızca **kendi randevularını** görür; panel varsayılan olarak bugünü gösterir, önceki/sonraki güne geçilebilir
  ya da tüm tarihler durum filtresiyle listelenebilir. Randevuları onaylar / reddeder / tamamlar.
- Tamamlanan randevu için **muayene notu** (tanı, tedavi, öneriler) girer.

**Giriş ve ana sayfa**
- `/` adresi bir tanıtım sahnesidir; "Kliniğe gir" giriş sayfasını, "Üye ol" kayıt sayfasını açar.
- Girişten sonra herkes **ana sayfaya** gelir. Ana sayfa liste sayfalarını tekrar etmez, role göre kişisel bir özettir:
  üye sıradaki randevusunu, yaklaşan aşıları ve boş saatleri; hekim günün programını; admin günün sayılarını,
  bu ayın cirosunu ve önümüzdeki 7 günün doluluğunu görür.

**Ek olarak**
- Uygulamanın verileri bir **REST API** ile dışarıya açılır (bkz. [Bölüm 6](#6-rest-api)).
- Uygulama, yapay zekâ asistanlarının (Claude Desktop, VS Code, MCP Inspector) çağırabileceği bir **MCP sunucusu** içerir
  (bkz. [Bölüm 7](#7-mcp-sunucusu-yapay-zekâ-entegrasyonu)). Örneğin asistana *"Lokum'un bir sonraki aşısı ne zaman?"*
  ya da *"Yarın sabah Lokum için genel muayene randevusu al"* denebilir.

> Ödev maddelerinin kodda **tam olarak nerede** karşılandığı (dosya + satır) [docs/GELISTIRME_NOTLARI.md](docs/GELISTIRME_NOTLARI.md)
> dosyasındaki kontrol listesindedir. Kod içinde de her madde `// ÖDEV 4.2 — ...` biçiminde yorumla işaretlidir.

---

## 2. Kullanılan Teknolojiler

| Katman | Teknoloji |
|---|---|
| Çatı | ASP.NET Core MVC, .NET 10, C# |
| Veritabanı | PostgreSQL 17 (Docker konteynerinde) |
| ORM | Entity Framework Core 10 (Code-First, Migrations) + Npgsql |
| Kimlik | ASP.NET Core Identity (çerez tabanlı giriş, roller, parola hash'leme, hesap kilitleme) |
| Arayüz | Razor View, Tag Helper, Partial View, Bootstrap 5, jQuery (AJAX), jQuery Validation |
| REST API | `[ApiController]`, DTO (record), OpenAPI belgesi + **Scalar** arayüzü (`/scalar`) |
| Yapay zekâ | **Model Context Protocol**: `ModelContextProtocol.AspNetCore` 2.4 (Streamable HTTP, `/mcp`) |

**Mimari:** Tek proje, katmanlı yapı. `Controllers` (MVC), `Controllers/Api` (REST) ve `Mcp` (MCP araçları)
hepsi **aynı** `Services` katmanını çağırır. Servisler `Data/UygulamaDbContext` (EF Core) üzerinden PostgreSQL'e erişir.
İş kuralı (örneğin çakışma kontrolü) yalnızca serviste yazılıdır; bu yüzden MVC formu, REST API ve MCP aracı aynı kurala uyar.

```mermaid
flowchart LR
    T[Tarayıcı<br/>Razor + jQuery] -->|form POST| MVC[MVC Controller'lar]
    T -->|AJAX GET/POST| API[REST API<br/>/api/...]
    AI[AI asistanı<br/>Claude / VS Code / Inspector] -->|JSON-RPC + Bearer| MCP[MCP sunucusu<br/>/mcp]
    MVC --> S[Servis katmanı<br/>RandevuServisi, MusaitlikServisi...]
    API --> S
    MCP --> S
    S --> DB[(PostgreSQL<br/>Docker)]
```

---

## 3. Roller ve Yetkiler

Admin, hekim ve üyeler için **ayrı tablo yoktur**. Herkes tek bir kullanıcı tablosunda (`AspNetUsers`, sınıf adı `Kullanici`)
durur; kim olduğu **rol** ile belirlenir (`AspNetRoles` + `AspNetUserRoles` ara tablosu). Hekimin mesleki bilgileri
(unvan, uzmanlık, müsaitlik) ayrı `Veterinerler` tablosundadır ve `KullaniciId` ile kullanıcıya bağlıdır.

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Klinik, çalışma saati, hizmet, uzmanlık, hekim ve müsaitlik CRUD; tüm randevuları görme, onay/red/iptal/silme; rapor |
| **Veteriner** | Yalnızca kendi randevularını görme, onaylama/reddetme/tamamlama; muayene notu girme |
| **Uye** (hayvan sahibi) | Kendi hayvanları ve aşı kayıtları için CRUD; randevu alma/düzenleme/iptal; MCP erişim anahtarı üretme |

Kayıt sayfasından gelen her kullanıcı **her zaman** `Uye` rolüyle oluşturulur. Admin hesabı ödevde verildiği gibi
uygulama ilk açıldığında otomatik oluşturulur (parola hash'lenerek).

---

## 4. Veritabanı (ER Diyagramı)

Veritabanı EF Core **Code-First** ile oluşturulur. Üç migration var:

| Migration | Tarih | Ne yapar |
|---|---|---|
| `20261117143347_IlkOlusturma` | 17.11 | Bütün tablolar, ilişkiler, indeksler (Identity tabloları dahil) |
| `20261206204958_AsiKaydiEkleyen` | 06.12 | `AsiKayitlari.EkleyenKullaniciId` sütunu + `AspNetUsers`'a yabancı anahtar (kullanıcı silinirse `NULL`). Eski kayıtlar `NULL` kalır, yani "klinik kaydı" sayılır |
| `20261217193625_FotografKaldirildi` | 17.12 | `EvcilHayvanlar.FotografDosyaAdi` sütunu kaldırıldı (hayvan fotoğrafı özelliği çıkarıldı) |

Üç migration'ın birlikte ürettiği SQL betiği: [docs/veritabani-olusturma.sql](docs/veritabani-olusturma.sql)
(`dotnet ef migrations script` ile üretildi; boş bir veritabanında çalıştırılınca uygulamanın oluşturduğu şemanın aynısı çıkar).

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : ""
    AspNetRoles ||--o{ AspNetUserRoles : ""
    AspNetUsers ||--o| Veterinerler : "hekim hesabı"
    AspNetUsers ||--o{ EvcilHayvanlar : "sahibi"
    AspNetUsers ||--o{ McpErisimAnahtarlari : "MCP anahtarı"
    AspNetUsers |o--o{ AsiKayitlari : "ekleyen"
    Klinikler ||--o{ CalismaSaatleri : ""
    Klinikler ||--o{ Hizmetler : ""
    Klinikler ||--o{ Veterinerler : ""
    Veterinerler ||--o{ VeterinerMusaitlikleri : ""
    Veterinerler ||--o{ VeterinerUzmanliklari : ""
    Uzmanliklar ||--o{ VeterinerUzmanliklari : ""
    Veterinerler ||--o{ VeterinerHizmetleri : ""
    Hizmetler ||--o{ VeterinerHizmetleri : ""
    EvcilHayvanlar ||--o{ AsiKayitlari : ""
    EvcilHayvanlar ||--o{ Randevular : ""
    Hizmetler ||--o{ Randevular : ""
    Veterinerler ||--o{ Randevular : ""
    Randevular ||--o| MuayeneNotlari : ""

    AspNetUsers {
        string Id PK
        string AdSoyad
        string Email
        string PasswordHash
    }
    AspNetRoles {
        string Id PK
        string Name "Admin, Veteriner, Uye"
    }
    Klinikler {
        int Id PK
        string Ad
        string Adres
        string Telefon
    }
    CalismaSaatleri {
        int Id PK
        int KlinikId FK
        int Gun
        bool Kapali
        time AcilisSaati
        time KapanisSaati
    }
    Hizmetler {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    Uzmanliklar {
        int Id PK
        string Ad
    }
    Veterinerler {
        int Id PK
        string KullaniciId FK
        string AdSoyad
        string Unvan
        bool Aktif
    }
    VeterinerMusaitlikleri {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvanlar {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
    }
    AsiKayitlari {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        string EkleyenKullaniciId FK "boş = klinik kaydı"
    }
    Randevular {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime BaslangicZamani
        datetime BitisZamani
        int SureDakika "hizmetten kopya"
        decimal Ucret "hizmetten kopya"
        int Durum "Bekliyor/Onaylandi/Reddedildi/Tamamlandi/IptalEdildi"
        string RedNedeni
    }
    MuayeneNotlari {
        int Id PK
        int RandevuId FK "unique"
        string Teshis
        string Tedavi
    }
    McpErisimAnahtarlari {
        int Id PK
        string KullaniciId FK
        string AnahtarHash "SHA-256, unique"
        string OnEk
        bool IptalEdildi
    }
```

**Önemli tasarım kararları**
- `Randevular.SureDakika` ve `Ucret`, randevu anında hizmetten **kopyalanır**. Admin sonradan hizmetin fiyatını değiştirse bile
  eski randevuların ücreti değişmez.
- `Randevular.BitisZamani` = başlangıç + hizmet süresi. Çakışma kontrolü bu sütunla yapılır.
- Hekim ↔ uzmanlık ve hekim ↔ hizmet ilişkileri **çoka çok**tur (`VeterinerUzmanliklari`, `VeterinerHizmetleri` ara tabloları).

---

## 5. Ekran Görüntüleri

| | |
|---|---|
| **Giriş sahnesi** (`/`, Three.js ile dönen köpek modeli) | **Kayıt** (sunucu + istemci doğrulaması) |
| ![](docs/ekran-goruntuleri/18-giris-sahnesi.png) | ![](docs/ekran-goruntuleri/03-kayit-dogrulama.png) |
| **Üye ana sayfası** (sıradaki randevu, aşılar, boş saatler API'den) | **Hekim ana sayfası** (günün programı) |
| ![](docs/ekran-goruntuleri/01-ana-sayfa.png) | ![](docs/ekran-goruntuleri/19-hekim-ana-sayfa.png) |
| **Hekimler** (liste jQuery ile REST API'den geliyor) | **Evcil hayvan ekleme** |
| ![](docs/ekran-goruntuleri/02-hekimler-api.png) | ![](docs/ekran-goruntuleri/04-hayvan-ekle-formu.png) |
| **Hayvan detayı** (aşı takvimi REST API'den) | **Randevu alma** (4 adım; uygun hekim/saat API'den) |
| ![](docs/ekran-goruntuleri/05-hayvan-detay-asi-takvimi.png) | ![](docs/ekran-goruntuleri/06-randevu-al-uygun-saatler.png) |
| **Randevu detayı** ("Bekliyor") | **Profil** (MCP erişim anahtarı) |
| ![](docs/ekran-goruntuleri/07-randevu-detay-bekliyor.png) | ![](docs/ekran-goruntuleri/08-profil-mcp-anahtari.png) |
| **Hekim paneli** (günlük görünüm, tarih ve durum filtresi) | **Muayene notu** |
| ![](docs/ekran-goruntuleri/09-hekim-paneli.png) | ![](docs/ekran-goruntuleri/10-hekim-muayene-notu.png) |
| **Admin paneli** (bugünkü sayılar, aylık ciro, 7 günlük doluluk) | **Hekim müsaitlik aralıkları** |
| ![](docs/ekran-goruntuleri/11-admin-paneli.png) | ![](docs/ekran-goruntuleri/12-admin-hekim-musaitlik.png) |
| **Hizmet yönetimi** | **Hizmet raporu** (REST API'den, grafikli) |
| ![](docs/ekran-goruntuleri/13-admin-hizmetler.png) | ![](docs/ekran-goruntuleri/14-admin-rapor-api.png) |
| **Tüm randevular** (onay / red, sayfalı) | **REST API arayüzü** (Scalar, `/scalar`) |
| ![](docs/ekran-goruntuleri/15-admin-randevular.png) | ![](docs/ekran-goruntuleri/16-scalar-rest-api.png) |
| **Rapor: hekimlere göre** (ikinci API ucu) | |
| ![](docs/ekran-goruntuleri/20-admin-hekim-raporu.png) | |

---

## 6. REST API

REST API, `Controllers/Api/` klasöründeki `[ApiController]` sınıflarıdır. Entity yerine **DTO** döner
(`Dtos/ApiDtolari.cs`) ve doğru HTTP durum kodlarını kullanır. Tüm uçlar uygulama çalışırken
**http://localhost:5078/scalar** adresinden denenebilir (OpenAPI belgesi: `/openapi/v1.json`).

Kimlik doğrulama, siteye giriş yapınca oluşan **çerez** ile yapılır. Giriş yapılmadan korumalı bir uca istek atılırsa
giriş sayfasına yönlendirme (302) **yapılmaz**, doğrudan `401` döner; rol yetmiyorsa `403` döner.

### 6.1 Uç listesi

| Metot | Adres | Yetki | Açıklama | Durum kodları |
|---|---|---|---|---|
| GET | `/api/hizmetler` | Herkes | Aktif hizmetler (süre, ücret) | 200 |
| GET | `/api/veterinerler?uzmanlik=Cerrahi` | Herkes | Tüm hekimler, isteğe bağlı uzmanlığa göre LINQ filtresi | 200 |
| GET | `/api/veterinerler/{id}` | Herkes | Tek hekim | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-01` | Herkes | **Belirli tarihte seçilen hizmet için uygun hekimler** ve boş saatleri | 200, 400, 404 |
| GET | `/api/evcil-hayvanlar` | Giriş | Kullanıcının hayvanları | 200, 401 |
| GET | `/api/evcil-hayvanlar/{id}/asilar` | Giriş | **Bir hayvanın aşı geçmişi ve yaklaşan aşıları** | 200, 401, 404 |
| GET | `/api/randevular` | Giriş | Kullanıcının randevuları (Admin: hepsi, hekim: kendisininkiler) | 200, 401 |
| GET | `/api/randevular/{id}` | Giriş | Tek randevu | 200, 401, 404 |
| POST | `/api/randevular` | Giriş + CSRF token | **Yeni randevu oluşturma (veritabanına yazma)** | 201, 400, 401, 404 |
| GET | `/api/raporlar/hizmet-ozeti?baslangic=...&bitis=...` | Admin | **Hizmet türüne göre randevu sayısı ve ciro** (LINQ GroupBy) | 200, 400, 401, 403 |
| GET | `/api/raporlar/hekim-ozeti?baslangic=...&bitis=...` | Admin | Aynı rapor hekime göre: randevu, tamamlanan, toplam süre (dk), ciro | 200, 400, 401, 403 |

### 6.2 REST API'nin site içinde tüketildiği yerler

API yalnızca dışarıya açık değil, sitenin kendisi de jQuery `$.getJSON` / `$.ajax` ile kullanıyor:

| Sayfa | Çağrılan uç | Dosya |
|---|---|---|
| Hekimlerimiz (uzmanlık filtresiyle) | `GET /api/veterinerler?uzmanlik=` | `Views/Home/Hekimler.cshtml` |
| Randevu al / düzenle (tarih + hizmet seçilince boş saat düğmeleri) | `GET /api/veterinerler/uygun` | `Views/Randevu/Form.cshtml` |
| Evcil hayvan detayı → "Yaklaşan aşılar" kutusu | `GET /api/evcil-hayvanlar/{id}/asilar` | `Views/EvcilHayvan/Detay.cshtml` |
| Admin → Hizmet raporu (tarih aralığı seçilip grafik ve iki tablo doldurulur; iki istek `$.when` ile paralel) | `GET /api/raporlar/hizmet-ozeti`, `GET /api/raporlar/hekim-ozeti` | `Areas/Admin/Views/Rapor/Index.cshtml` |

### 6.3 Örnek istek ve cevaplar

Aşağıdaki cevaplar uygulama örnek verilerle çalışırken alınmıştır.

**Belirli tarihte seçilen hizmet için uygun hekimler**

```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-01
```
```json
200 OK
[
  {
    "veterinerId": 2,
    "adSoyad": "Can Demir",
    "unvan": "Vet. Hek.",
    "uzmanliklar": ["Dermatoloji", "Egzotik Hayvan"],
    "bosSaatler": ["10:00", "10:15", "10:30", "...", "15:30"]
  },
  {
    "veterinerId": 1,
    "adSoyad": "Elif Kaya",
    "unvan": "Uzm. Vet. Hek.",
    "uzmanliklar": ["Cerrahi", "Küçük Hayvan"],
    "bosSaatler": ["09:00", "09:15", "...", "11:30", "13:00", "...", "16:30"]
  }
]
```
> Elif Kaya'nın 11:30'dan sonra 13:00'e kadar boş saati yok: müsaitliği 09–12 ve 13–17, Genel Muayene 30 dakika,
> 11:45'te başlayan randevu 12:15'te biterdi ve müsaitlik aralığının dışına taşardı.

**Bir hayvanın aşı geçmişi ve yaklaşan aşıları**

```http
GET /api/evcil-hayvanlar/1/asilar
Cookie: .AspNetCore.Identity.Application=...
```
```json
200 OK
{
  "evcilHayvanId": 1,
  "hayvanAdi": "Lokum",
  "tur": "Kedi",
  "gecmis": [
    { "id": 2, "asiAdi": "Kuduz Aşısı", "yapildigiTarih": "2026-10-28", "sonrakiDozTarihi": "2027-10-28", "kalanGun": 345, "notlar": null },
    { "id": 1, "asiAdi": "Karma Aşı",   "yapildigiTarih": "2026-09-18", "sonrakiDozTarihi": "2027-09-18", "kalanGun": 305, "notlar": null },
    { "id": 3, "asiAdi": "İç Parazit",  "yapildigiTarih": "2026-09-08", "sonrakiDozTarihi": "2026-12-07", "kalanGun": 20,  "notlar": "3 ayda bir tekrar" }
  ],
  "yaklasan": [
    { "id": 3, "asiAdi": "İç Parazit",  "sonrakiDozTarihi": "2026-12-07", "kalanGun": 20, "...": "..." },
    { "id": 1, "asiAdi": "Karma Aşı",   "sonrakiDozTarihi": "2027-09-18", "kalanGun": 305, "...": "..." },
    { "id": 2, "asiAdi": "Kuduz Aşısı", "sonrakiDozTarihi": "2027-10-28", "kalanGun": 345, "...": "..." }
  ]
}
```

**Hizmet türüne göre randevu sayısı ve ciro raporu** (Admin)

```http
GET /api/raporlar/hizmet-ozeti?baslangic=2026-01-01&bitis=2026-12-31
```
```json
200 OK
[
  { "hizmetId": 1, "hizmetAdi": "Genel Muayene", "randevuSayisi": 4, "tamamlananSayisi": 2, "ciro": 1200.00,
    "ortalamaUcret": 600.00, "farkliHayvanSayisi": 3 },
  { "hizmetId": 6, "hizmetAdi": "Diş Temizliği", "randevuSayisi": 1, "tamamlananSayisi": 0, "ciro": 0.0,
    "ortalamaUcret": 2000.00, "farkliHayvanSayisi": 1 }
]
```
> Ciro yalnızca **tamamlanan** randevuların ücretlerinin toplamıdır. `ortalamaUcret` randevuya kopyalanan ücretlerin ortalaması
> (`Average` → SQL `AVG`), `farkliHayvanSayisi` aynı hayvanı bir kez sayar (`Select(...).Distinct().Count()` → `COUNT(DISTINCT ...)`).

**Randevu oluşturma: başarılı**

```http
POST /api/randevular
Content-Type: application/json
RequestVerificationToken: <sayfadaki gizli __RequestVerificationToken alanının değeri>

{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-01T10:30:00", "sahipNotu": "Kontrol" }
```
```json
201 Created
Location: /api/randevular/6

{
  "id": 6, "evcilHayvanId": 1, "hayvanAdi": "Lokum", "hizmet": "Genel Muayene", "veteriner": "Elif Kaya",
  "baslangic": "2026-12-01T10:30:00", "bitis": "2026-12-01T11:00:00",
  "sureDakika": 30, "ucret": 600.00, "durum": "Bekliyor", "sahipNotu": "Kontrol"
}
```

**Randevu oluşturma: çakışma (sistem uyarır)**

```http
POST /api/randevular
{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-11-24T14:15:00" }
```
```json
400 Bad Request
{ "hata": "Elif Kaya 24.11.2026 14:00–14:30 arası başka bir randevuda (Genel Muayene). Seçtiğiniz 14:15–14:45 aralığı bununla çakışıyor." }
```

**Randevu oluşturma: CSRF token'ı yok**

Uç oturum çereziyle çalıştığı için MVC formları gibi CSRF token'ı ister (`[ValidateAntiForgeryToken]`).
`RequestVerificationToken` başlığı gönderilmezse veya yanlışsa `400 Bad Request` döner. Scalar arayüzünden
denerken değeri, giriş yapılmış herhangi bir sayfanın kaynağındaki `__RequestVerificationToken` alanından kopyalayın.

**Randevu oluşturma: eksik alan (otomatik model doğrulaması)**

```json
400 Bad Request
{ "title": "One or more validation errors occurred.", "status": 400,
  "errors": { "EvcilHayvanId": ["EvcilHayvanId zorunludur."] } }
```

**Diğer durum kodları**

| İstek | Sonuç |
|---|---|
| Giriş yapmadan `GET /api/evcil-hayvanlar` | `401 Unauthorized` |
| Üye hesabıyla `GET /api/raporlar/hizmet-ozeti` | `403 Forbidden` |
| ayse@ornek.com ile **başkasının** hayvanı: `GET /api/evcil-hayvanlar/3/asilar` | `404 Not Found` |
| `GET /api/veterinerler/999` | `404 Not Found` + `{ "hata": "Hekim bulunamadı." }` |

---

## 7. MCP Sunucusu (Yapay Zekâ Entegrasyonu)

**MCP (Model Context Protocol)**, bir yapay zekâ asistanının dış uygulamalardaki "araçları" (tool) çağırmasını sağlayan
açık bir protokoldür. Bu projede uygulama bir **MCP sunucusudur**: asistan, kullanıcının adına klinik verilerini okuyabilir
ve randevu oluşturabilir. Asistan **istemci**, bizim uygulamamız **sunucu**dur.

- **Adres:** `POST http://localhost:5078/mcp` (Streamable HTTP taşıma, JSON-RPC 2.0)
- **Kod:** `Mcp/KlinikAraclari.cs` (araçlar), `Mcp/McpAnahtarKimlikDogrulama.cs` (kimlik doğrulama), `Program.cs` (kayıt)
- **Kütüphane:** resmi C# SDK'sı `ModelContextProtocol.AspNetCore`

### 7.1 Araçlar

| Araç | Tür | Parametreler | Ne yapar |
|---|---|---|---|
| `hizmetler` | okuma | – | Hizmetleri id, süre, ücret ile listeler |
| `hayvanlarim` | okuma | – | Kullanıcının evcil hayvanları |
| `randevularim` | okuma | – | Kullanıcının randevuları ve durumları |
| `uygun_saatler` | okuma | `hizmetId`, `tarih` | O gün o hizmet için boş hekimler ve saatler |
| `asi_takvimi` | okuma | `hayvanAdi` | Hayvanın geçmiş ve yaklaşan aşıları ("Lokum'un sonraki aşısı ne zaman?"); geciken aşı varsa sıradakiyle birlikte söylenir |
| `randevu_olustur` | **yazma** | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `tur` (isteğe bağlı, aynı adlı hayvanlar için), `not` (isteğe bağlı) | "Bekliyor" durumunda randevu oluşturur; uygun değilse nedenini yazar |

Araçlar iş kuralını kendileri yazmaz: `randevu_olustur`, MVC formu ve `POST /api/randevular` ile **aynı**
`RandevuServisi.OlusturAsync` metodunu çağırır. Bu yüzden çakışma kontrolü üç yolda da aynıdır; çakışma varsa asistan
nedenini Türkçe olarak alır ve kullanıcıya iletir.

### 7.2 Yetkilendirme

MCP ucu herkese açık değildir:
1. Kullanıcı siteye giriş yapar, **Profil** sayfasından bir **MCP erişim anahtarı** üretir (`vk_...`). Anahtar yalnızca bir kez gösterilir;
   veritabanında yalnızca **SHA-256 özeti** saklanır. Anahtar istenince iptal edilebilir.
2. Asistan her istekte `Authorization: Bearer vk_...` başlığını gönderir.
3. `McpAnahtarKimlikDogrulama` anahtarı doğrular ve isteği **anahtarın sahibi** olarak çalıştırır.
4. Araçlar yalnızca o kullanıcının verisini görür. Başka birinin hayvanının adı verilirse "bulunamadı" döner.
5. Anahtarsız istek `401 Unauthorized` alır.

### 7.3 Bağlanma

**MCP Inspector (test aracı):**
```bash
npx @modelcontextprotocol/inspector@0.17.2 --cli http://localhost:5078/mcp --transport http \
  --header "Authorization: Bearer vk_ANAHTARINIZ" --method tools/list
```
```bash
npx @modelcontextprotocol/inspector@0.17.2 --cli http://localhost:5078/mcp --transport http \
  --header "Authorization: Bearer vk_ANAHTARINIZ" --method tools/call --tool-name asi_takvimi --tool-arg hayvanAdi=Lokum
```

**VS Code (GitHub Copilot, Agent modu):** depodaki [.vscode/mcp.json](.vscode/mcp.json) hazırdır. VS Code sunucuyu başlatırken anahtarı sorar.

**Claude Desktop:** `claude_desktop_config.json` içine:
```json
{
  "mcpServers": {
    "pati-veteriner-klinigi": {
      "command": "npx",
      "args": ["mcp-remote", "http://localhost:5078/mcp", "--header", "Authorization: Bearer vk_ANAHTARINIZ"]
    }
  }
}
```

![MCP Inspector çıktısı](docs/ekran-goruntuleri/17-mcp-inspector-cli.png)

**MCP Inspector arayüzü (tarayıcıda):**
```bash
npx -y @modelcontextprotocol/inspector@latest
```
Açılan sayfada **Add Servers → Add manually**: Server ID `pati-veteriner-klinigi`, Transport `streamable-http`,
URL `http://localhost:5078/mcp`. Sunucunun **Settings → Custom Headers** bölümüne `Authorization` = `Bearer vk_...`
yazılır, sunucu anahtarı açılır (Connected), **Tools** sekmesinden araç seçilip **Execute Tool** ile çağrılır.
Aşağıdaki görüntüler `ayse@ornek.com` hesabının anahtarıyla 04.12'de, örnek veri yenilenmeden önce alındı (hayvan adları o zamanki verilerdir); anahtar görüntülerde yer almıyor ve sonra iptal edildi.
(Inspector'ın eski 0.17 sürümünün arayüz proxy'si Node.js 25'te bağlantı sırasında çöküyor; arayüz için güncel sürüm kullanıldı.)

| `asi_takvimi` (hayvanAdi = Boncuk; 04.12, eski örnek veri) | `randevu_olustur` (Pamuk, Genel Muayene, Elif Kaya; 04.12, eski örnek veri) |
|---|---|
| ![](docs/ekran-goruntuleri/21-mcp-inspector-asi-takvimi.png) | ![](docs/ekran-goruntuleri/22-mcp-inspector-randevu-olustur.png) |

`randevu_olustur` ile oluşan randevu sitede de görünür (Randevularım, "Bekliyor"); çünkü araç, form ve REST API ile
aynı `RandevuServisi.OlusturAsync` metodunu çağırır.

---

## 8. Güvenlik ve Yetkilendirme

- **Başkasının kaydına erişim (IDOR) engeli:** Servis sorguları `YetkiSorgulari` uzantılarıyla kullanıcıya göre filtrelenir.
  Üye adres çubuğuna başkasının kaydının id'sini yazarsa kayıt "yokmuş gibi" davranılır ve **404** döner. Test edilen durumlar:

  | Deneme | Sonuç |
  |---|---|
  | ayse → `/EvcilHayvan/Detay/3` (Mehmet'in hayvanı) | 404 |
  | ayse → Mehmet'in randevusunun detayı | 404 |
  | ayse → `/api/evcil-hayvanlar/3/asilar` | 404 |
  | Hekim Can Demir → Elif Kaya'nın randevusu | 404 |
  | Üye → `/Admin/Panel` | 403 (Erişim engellendi sayfası) |
  | MCP: ayse'nin anahtarıyla `asi_takvimi(Kehribar)` | "bulunamadı" |

- **XSS:** Razor `@` ile yazılan her değer HTML olarak kodlanır; API'den gelen veriyi sayfaya basan JavaScript `guvenli()` ile kodlar.
  Bir değer `onsubmit="return confirm('…')"` gibi bir JavaScript dizesinin içine yazılıyorsa HTML kodlaması yetmez (tarayıcı `&#x27;`'i
  tırnağa geri çevirir), bu yüzden orada `JavaScriptEncoder.Default.Encode(...)` kullanılır (aşı ve uzmanlık silme onayları, test F8b).

- **İş kuralları (servis katmanında; MVC, REST API ve MCP aynı kuralı kullanır):**

  | Kural | Nerede | Sonuç |
  |---|---|---|
  | İleri tarihli bekleyen/onaylı randevusu olan hekim **Pasif** yapılamaz | `VeterinerServisi.GuncelleAsync` | Form hatası, randevu sayısıyla: "… ileri tarihli 2 bekleyen/onaylı randevusu var" |
  | Üye yalnızca **kendi eklediği** aşı kaydını düzenler/siler; hekimin/kliniğin girdiği kayıt (eski kayıtlar dahil, `EkleyenKullaniciId` boş) üye için salt okunur. Hekim ve Admin hepsini yönetir | `AsiServisi.YonetilebilirGetirAsync`, `YonetebilirMi` | Düğmeler gizli ("Klinik kaydı"); adresten `/AsiKaydi/Duzenle/{id}` veya POST ile zorlanırsa **404** |
  | İçinde ileri tarihli bekleyen/onaylı randevu kalan hekim **müsaitlik aralığı** silinemez | `VeterinerServisi.MusaitlikSilAsync` | Uyarı: "Pazartesi 13:00–17:00 aralığında ileri tarihli 1 bekleyen/onaylı randevu var…" |
  | İleri tarihli bekleyen/onaylı randevusu olan **hizmet hekimden çıkarılamaz** | `VeterinerServisi.GuncelleAsync` | Form hatası, hizmet adı ve randevu sayısıyla |
  | Klinikte **kapatılan gün veya daraltılan saat**, ileri tarihli bekleyen/onaylı bir randevuyu dışarıda bırakıyorsa kaydedilmez | `KlinikServisi.GuncelleAsync` | Form hatası, randevu sayısı ve etkilenen günlerle |
  | MCP `randevu_olustur`: kullanıcının **aynı adlı birden fazla hayvanı** varsa biri seçilmez | `KlinikAraclari.RandevuOlustur` | Hayvanlar türleriyle listelenir; asistan kullanıcıya sorup aracı `tur` ile yeniden çağırır |
  | **Tamamlanmış randevu** (muayene geçmişi, ciro) kalıcı silinemez | `RandevuServisi.SilAsync` | Admin detayında "Kalıcı olarak sil" görünmez; zorlanırsa uyarı |
  | **Aktif hekim en az bir hizmet** vermeli | `VeterinerServisi.EkleAsync` / `GuncelleAsync` | Form hatası (hizmetsiz hekim randevu listelerinde hiç görünmezdi) |
  | Aşının yapıldığı tarih **doğum tarihinden önce** olamaz; doğum tarihi de ilk aşının ilerisine alınamaz | `AsiServisi.TarihKontrol`, `EvcilHayvanServisi.GuncelleAsync` | Form hatası, tarihle |
  | Randevu en fazla **180 gün sonrasına** alınabilir | `MusaitlikServisi.EnFazlaGunSonra` | Form tarih alanında `max`; REST API 400, MCP açıklama |
  | Hekime klinik **kapalıyken veya saatlerinin tamamen dışında** müsaitlik aralığı eklenemez | `VeterinerServisi.MusaitlikEkleAsync` | Uyarı, kliniğin o günkü saatleriyle |
  | Randevu yalnızca boş saat listesindeki **15 dakikalık adımlarda** başlar (10:07 olmaz) | `MusaitlikServisi.RandevuUygunMuAsync` | Formda yalnızca listedeki saatler; REST API 400, MCP açıklama |

- **Parolalar:** Identity tarafından hash'lenerek saklanır; 5 hatalı girişte hesap 5 dakika kilitlenir.
- **CSRF:** Tüm POST formlarında `[ValidateAntiForgeryToken]`; çerez `HttpOnly` + `SameSite=Lax`.
- **Doğrulama:** ViewModel'lerde DataAnnotations; hem sunucuda (`ModelState`) hem tarayıcıda (jQuery Validation).
- **Gizli bilgiler depoda yok:** Veritabanı parolası yalnızca `.env` (git'e girmez) ve `dotnet user-secrets` içindedir.
  Depoda yalnızca örnek dosya `.env.example` vardır.

---

## 9. Kurulum ve Çalıştırma

**Gerekenler:** .NET 10 SDK, Docker Desktop, (MCP Inspector için) Node.js.

```bash
git clone https://github.com/tunahntopbas/veteriner-klinigi.git
cd veteriner-klinigi
```

**1) Ortam dosyası:** örnek dosyayı kopyalayıp `POSTGRES_PASSWORD` değerini değiştirin.
```bash
cp .env.example .env
```

**2) PostgreSQL'i Docker'da başlatın:**
```bash
docker compose up -d
```

**3) Bağlantı dizesini user-secrets'a yazın** (parola `.env` dosyasındakiyle aynı olmalı):
```bash
cd VeterinerKlinigi
dotnet user-secrets set "ConnectionStrings:VarsayilanBaglanti" "Host=localhost;Port=5432;Database=veteriner_klinigi;Username=veteriner;Password=PAROLANIZ"
```

**4) Veritabanını oluşturun:**
```bash
dotnet tool install --global dotnet-ef
dotnet ef database update
```
> Bu adım atlanırsa da sorun olmaz: uygulama açılışta bekleyen migration'ları kendisi uygular ve örnek verileri ekler.

**5) Uygulamayı çalıştırın:**
```bash
dotnet run
```
Tarayıcıda **http://localhost:5078** · REST API arayüzü **http://localhost:5078/scalar** · MCP ucu **http://localhost:5078/mcp**

### Sunum sabahı: örnek veriyi bugüne taşıma

Örnek randevular veritabanının ilk oluşturulduğu güne göre eklenir; haftalar sonra ana sayfa ve paneller boş görünür.
**Sunum sabahı** uygulamayı bir kez şu bayrakla başlatın:
```bash
cd VeterinerKlinigi
dotnet run -- --demo-yenile
```
Örnek randevular, aşılar ve muayene notları **bugüne göre** yeniden yazılır: bugün 5 randevu (onaylı ve bekleyen),
yakın geçmişte tamamlanmış randevular ve muayene notları (ciro ve rapor dolu), birer reddedilmiş ve iptal edilmiş randevu,
ileriki günlerde randevular, Kont'ta 1 gecikmiş aşı. Kullanıcılar, hekimler, hizmetler, hayvanlar ve MCP anahtarları **kalır**;
**tüm randevular** silinip yeniden oluşturulur. Konsolda `demo-yenile: ... yeniden yazıldı` satırı görünür,
uygulama normal şekilde çalışmaya devam eder. Kod: `Data/DemoVerisi.cs`.

### Uç durum testleri

`tests/uc_durum_testleri.py`, çalışan uygulamaya gerçek istekler göndererek iş kurallarını dener: çakışan randevu, kapalı gün,
öğle arası, geçmiş tarih, uygun saatler, hekim ve hayvan API'lerinin yanıtları (uzmanlık filtresi, 400/404), başkasının hayvanı/randevusu (404), onay → tamamlama → muayene notu sırası, yetkisiz istekler (401/403),
raporlar ve sayfalama, CSRF token'ı, zorunlu red nedeni, hekimi pasif yapma, hekimden hizmet çıkarma, müsaitlik silme ve klinik
saatlerini daraltma kuralları, aşı kaydı yetkisi ve tarihleri, muayene geçmişi olan hayvan ve randevunun silinememesi,
180 günlük randevu sınırı, silme onayında XSS ve MCP (araç listesi, anahtarsız ve iptal edilmiş anahtarla 401, başkasının hayvanı,
randevu oluşturma, çakışma nedeni). Ek Python paketi gerekmez.

```bash
# 1. terminal
cd VeterinerKlinigi && dotnet run
```
```bash
# 2. terminal (depo kök klasöründe)
python3 tests/uc_durum_testleri.py
```
Her test `GEÇTİ` / `KALDI` olarak yazılır, sonda `TOPLAM: 101/101 geçti` görünür. Testler kendi randevularını yaklaşık 5 hafta
sonraki bir Pazartesiye açar ve bitince siler; mevcut verilere dokunmaz.

---

## 10. Demo Hesapları

| Rol | E-posta | Parola |
|---|---|---|
| Admin | `g221210024@sakarya.edu.tr` | `sau` |
| Veteriner | `elif.kaya@patiklinik.com` | `Veteriner1!` |
| Veteriner | `can.demir@patiklinik.com` | `Veteriner1!` |
| Veteriner | `zeynep.arslan@patiklinik.com` | `Veteriner1!` |
| Veteriner | `burak.sahin@patiklinik.com` | `Veteriner1!` |
| Veteriner | `selin.aydin@patiklinik.com` | `Veteriner1!` |
| Veteriner | `mert.yildiz@patiklinik.com` | `Veteriner1!` |
| Üye | `ayse@ornek.com` (Lokum, Kont) | `Uye12345!` |
| Üye | `mehmet@ornek.com` (Kehribar) | `Uye12345!` |
| Üye | `deniz@ornek.com` (Mango) | `Uye12345!` |

---

## 11. Proje Yapısı

```
veteriner-klinigi/
├── docker-compose.yml          PostgreSQL konteyneri
├── .env.example                örnek ortam değişkenleri (.env git'e girmez)
├── .vscode/mcp.json            VS Code MCP istemci ayarı
├── tests/uc_durum_testleri.py  uç durum testleri (çalışan uygulamaya karşı)
├── docs/
│   ├── GELISTIRME_NOTLARI.md   ödev maddesi ve dosya kontrol listesi, sunum soru-cevap
│   ├── veritabani-olusturma.sql
│   └── ekran-goruntuleri/
└── VeterinerKlinigi/
    ├── Program.cs              servis kayıtları + middleware hattı
    ├── Models/                 entity sınıfları
    ├── Data/                   UygulamaDbContext, Roller, VeriTohumlayici (örnek veri)
    ├── Migrations/
    ├── Services/               iş kuralları (MVC, API ve MCP'nin ortak katmanı)
    ├── ViewModels/             form modelleri
    ├── Dtos/                   REST API DTO'ları
    ├── Controllers/            MVC controller'ları (üye + herkese açık)
    ├── Controllers/Api/        REST API controller'ları
    ├── Mcp/                    MCP araçları ve anahtar doğrulaması
    ├── Areas/Admin/            Admin paneli
    ├── Areas/Hekim/            Veteriner hekim paneli
    ├── Views/                  Razor görünümleri ve partial'lar
    └── wwwroot/                CSS, JS, Bootstrap, jQuery, Three.js, yazı tipleri, 3D model
```

---

## 12. Kullanılan Dış Kaynaklar ve Lisanslar

Tüm dosyalar projenin içindedir (`wwwroot/`); uygulama çalışırken internete bağlanmaz.

| Kaynak | Nerede | Lisans |
|---|---|---|
| Bootstrap 5.3, jQuery, jQuery Validation | `wwwroot/lib/` | MIT |
| [Three.js](https://threejs.org) r170 (giriş sahnesindeki 3D çizim) | `wwwroot/lib/three/` | MIT |
| 3D model: "Shiba Inu", [Quaternius](https://quaternius.com), [poly.pizza/m/y4wdQpg767](https://poly.pizza/m/y4wdQpg767) | `wwwroot/models/shiba-inu.glb` | CC0 1.0 (kamu malı) |
| Yazı tipi: Plus Jakarta Sans | Google Fonts; dosyalar projede (`wwwroot/fonts`, `wwwroot/css/yazi-tipleri.css`) | SIL Open Font License 1.1 |
