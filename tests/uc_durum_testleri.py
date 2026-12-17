"""
Uç durum (regresyon) testleri — Pati Veteriner Kliniği

Çalışan uygulamaya gerçek HTTP istekleri gönderir: REST API çağrıları ve MVC formlarının POST'ları
(antiforgery token'ı sayfadan alınır, giriş çerezi saklanır). Randevu kurallarını, onay akışını,
yetki kontrollerini (IDOR, 401/403), raporları, sayfalamayı, hekim/müsaitlik kurallarını,
aşı kaydı yetkisini ve hayvan silme kuralını dener.

Nasıl çalıştırılır (README §9'daki kurulum yapılmış olmalı):
    1) Uygulamayı başlatın:          cd VeterinerKlinigi && dotnet run
    2) Başka bir terminalde:          python3 tests/uc_durum_testleri.py

Gerekenler: Python 3.9+ (ek paket yok), Docker'da çalışan PostgreSQL (konteyner adı veteriner-postgres),
örnek verilerle oluşmuş veritabanı (demo hesapları README §10).

Testler kendi randevularını ~5 hafta sonraki bir Pazartesiye oluşturur ve sonunda siler; geçici aşı kaydı ve
test hayvanı da aynı çalıştırmada silinir. Mevcut veriye dokunmaz, art arda çalıştırılabilir.
"Saati gelmemiş randevu tamamlanamaz" kuralını aşmak için bir test randevusu kısa süreliğine geçmişe taşınır
(docker exec ile psql), tamamlanır ve geri alınır.

Ortam değişkenleri (isteğe bağlı): VK_ADRES (varsayılan http://localhost:5078), VK_DB_KONTEYNER (veteriner-postgres)
Çıkış kodu: hepsi geçerse 0, değilse 1.
"""
import os
import subprocess
import json, re, sys, http.cookiejar, urllib.request, urllib.parse, urllib.error, html
from datetime import date, datetime, timedelta

B = os.environ.get("VK_ADRES", "http://localhost:5078")
KONTEYNER = os.environ.get("VK_DB_KONTEYNER", "veteriner-postgres")

# Test günü: bugünden en az 35 gün sonraki Pazartesi (demo randevularıyla ve geçmişle çakışmasın).
_pzt = date.today() + timedelta(days=35)
_pzt += timedelta(days=(7 - _pzt.weekday()) % 7)
GUN = _pzt.isoformat()                                   # Pazartesi
PAZAR = (_pzt - timedelta(days=1)).isoformat()
CUMARTESI = (_pzt - timedelta(days=2)).isoformat()
DUN = (date.today() - timedelta(days=1)).isoformat()
sonuclar = []

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **k): return None

class Oturum:
    def __init__(self, e, s):
        self.jar = http.cookiejar.CookieJar()
        self.op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.jar), NoRedirect)
        self.e = e
        t = self.token("/Hesap/Giris")
        kod, _, _ = self.istek("POST", "/Hesap/Giris", form={"Eposta": e, "Sifre": s, "__RequestVerificationToken": t})
        assert kod == 302, f"giris {e} {kod}"

    def istek(self, m, yol, form=None, js=None, bas=None):
        veri, bas = None, dict(bas or {})
        if form is not None: veri = urllib.parse.urlencode(form, doseq=True).encode()
        if js is not None: veri = json.dumps(js).encode(); bas["Content-Type"] = "application/json"
        r = urllib.request.Request(B + yol, data=veri, method=m, headers=bas)
        try:
            with self.op.open(r) as c: return c.status, c.read().decode(), c.headers
        except urllib.error.HTTPError as h: return h.code, h.read().decode(errors="ignore"), h.headers

    def token(self, yol="/"):
        _, g, _ = self.istek("GET", yol)
        return re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', g).group(1)

    def post(self, yol, alanlar=None, token_sayfa="/Profil"):
        f = dict(alanlar or {}); f["__RequestVerificationToken"] = self.token(token_sayfa)
        kod, g, h = self.istek("POST", yol, form=f)
        hedef = (h.get("Location") or "").replace(B, "") or None
        mesaj = ""
        if kod == 302 and hedef:
            _, g2, _ = self.istek("GET", hedef)
            m = re.search(r'class="alert alert-(success|danger)[^"]*"[^>]*>\s*(.*?)\s*<(?:button|/div)', g2, re.S)
            mesaj = (m.group(1) + ": " + html.unescape(re.sub("<[^>]+>", "", m.group(2))).strip()) if m else ""
        elif kod == 200:
            m = re.search(r'validation-summary-errors[^>]*>.*?<li>(.*?)</li>', g, re.S)
            mesaj = "form-hatasi: " + html.unescape(m.group(1)) if m else ""
        return kod, mesaj

def sql(q): subprocess.run(["docker", "exec", KONTEYNER, "psql", "-U", "veteriner", "-d", "veteriner_klinigi", "-qc", q], check=True, capture_output=True)
def sql_deger(q): return subprocess.run(["docker", "exec", KONTEYNER, "psql", "-U", "veteriner", "-d", "veteriner_klinigi", "-tAc", q], check=True, capture_output=True, text=True).stdout.strip()

def kontrol(ad, kosul, ayrinti=""):
    sonuclar.append((ad, kosul))
    print(("GEÇTİ " if kosul else "KALDI ") + ad + ("  | " + ayrinti if ayrinti else ""))

def randevu(o, hayvan, hizmet, vet, zaman, token=True):
    bas = {"RequestVerificationToken": o.token("/Profil")} if token else {}
    k, g, h = o.istek("POST", "/api/randevular", js={"evcilHayvanId": hayvan, "hizmetId": hizmet, "veterinerId": vet, "baslangic": zaman}, bas=bas)
    return k, (json.loads(g) if g.startswith("{") else g)

ayse = Oturum("ayse@ornek.com", "Uye12345!")
mehmet = Oturum("mehmet@ornek.com", "Uye12345!")
elif_ = Oturum("elif.kaya@patiklinik.com", "Veteriner1!")
can = Oturum("can.demir@patiklinik.com", "Veteriner1!")
admin = Oturum("g221210024@sakarya.edu.tr", "sau")

# ---------- A) Randevu oluşturma kuralları (REST, aynı servis MVC/MCP'de de) ----------
k, x = randevu(ayse, 1, 1, 1, f"{GUN}T10:00:00"); kontrol("A1 uygun saat -> 201", k == 201, str(x)[:90]); X = x.get("id")
kontrol("A1b durum Bekliyor, süre/ücret kopyalandı", x.get("durum") == "Bekliyor" and x.get("sureDakika") == 30 and float(x.get("ucret")) == 600.0 and x.get("bitis") == f"{GUN}T10:30:00")
k, x = randevu(ayse, 2, 1, 1, f"{GUN}T10:15:00"); kontrol("A2 çakışma (farklı hayvan, aynı hekim) -> 400", k == 400, str(x)[:120])
k, x = randevu(ayse, 1, 1, 1, f"{GUN}T10:30:00"); kontrol("A3 uç uca (10:30) -> 201", k == 201, str(x)[:60]); Y = x.get("id") if k == 201 else None
k, x = randevu(ayse, 1, 4, 1, f"{GUN}T09:00:00"); kontrol("A4 uzun hizmet (120 dk) mevcutlarla çakışır -> 400", k == 400, str(x)[:120])
k, x = randevu(ayse, 1, 1, 1, f"{PAZAR}T10:00:00"); kontrol("A5 Pazar kapalı -> 400", k == 400, str(x)[:80])
k, x = randevu(ayse, 1, 1, 1, f"{GUN}T12:00:00"); kontrol("A6 hekim öğle arası 12:00 -> 400", k == 400, str(x)[:100])
k, x = randevu(ayse, 1, 1, 1, f"{GUN}T11:45:00"); kontrol("A7 bitişi müsaitlik dışına taşan 11:45 -> 400", k == 400, str(x)[:100])
k, x = randevu(ayse, 1, 1, 1, f"{DUN}T10:00:00"); kontrol("A8 geçmiş tarih -> 400", k == 400, str(x)[:80])
k, x = randevu(ayse, 1, 7, 1, f"{GUN}T13:00:00"); kontrol("A9 hekimin vermediği hizmet (Tıraş) -> 400", k == 400, str(x)[:100])
k, x = randevu(ayse, 3, 1, 1, f"{GUN}T13:00:00"); kontrol("A10 başkasının hayvanı -> 404", k == 404, str(x)[:80])
k, x = randevu(ayse, 1, 1, 1, f"{CUMARTESI}T10:00:00"); kontrol("A11 klinik açık ama Elif Cumartesi müsait değil -> 400", k == 400, str(x)[:100])
k, x = randevu(ayse, 1, 1, 3, f"{GUN}T17:45:00"); kontrol("A12 Zeynep 17:45 + 30dk klinik kapanışını (18:00) aşar -> 400", k == 400, str(x)[:100])
k, x = randevu(ayse, 1, 1, 1, f"{GUN}T15:07:00"); kontrol("A13 listede olmayan saat (15:07) -> 400", k == 400 and "15 dakikalık" in str(x), f"{k} {str(x)[:100]}")
k, _ = randevu(ayse, 1, 999, 1, f"{GUN}T13:00:00"); kontrol("A14 olmayan hizmet -> 400/404", k in (400, 404), str(k))
k, x = randevu(ayse, 1, 1, 1, f"{GUN}T13:00:00", token=False); kontrol("A16 CSRF token'ı olmadan POST /api/randevular -> 400", k == 400, str(k))

# Uygun saatler API'si oluşturulan randevuları dolu göstermeli
k, g, _ = ayse.istek("GET", f"/api/veterinerler/uygun?hizmetId=1&tarih={GUN}")
elif_saat = next((h["bosSaatler"] for h in json.loads(g) if h["veterinerId"] == 1), [])
kontrol("A15 uygun_saatler 09:45/10:00/10:15/10:30 dolu, 09:30 ve 11:00 boş", all(s not in elif_saat for s in ["09:45", "10:00", "10:15", "10:30", "10:45"]) and "09:30" in elif_saat and "11:00" in elif_saat, ",".join(elif_saat[:8]))
k, g, _ = ayse.istek("GET", f"/api/veterinerler/uygun?hizmetId=1&tarih={DUN}"); kontrol("A17 uygun saatler geçmiş gün için sorgulanamaz -> 400", k == 400, f"{k} {g[:80]}")
k, g, _ = ayse.istek("GET", f"/api/veterinerler/uygun?hizmetId=999&tarih={GUN}"); kontrol("A18 olmayan hizmet için uygunluk -> 404", k == 404, f"{k} {g[:80]}")
k, g, _ = ayse.istek("GET", "/api/veterinerler?uzmanlik=cerrahi"); cerrahlar = json.loads(g) if k == 200 else []
kontrol("A19 uzmanlık filtresi büyük/küçük harf duyarsız, yalnızca cerrahlar döner", len(cerrahlar) > 0 and all(any("cerrahi" in u.lower() for u in h["uzmanliklar"]) for h in cerrahlar), ",".join(h["adSoyad"] for h in cerrahlar))
k, g, _ = ayse.istek("GET", "/api/veterinerler/999"); kontrol("A20 olmayan hekim -> 404", k == 404, f"{k} {g[:60]}")
# Randevu en fazla 180 gün sonrasına alınabilir (form, API, MCP aynı sınır); 181. günün Pazartesisi denenir
_uzak = date.today() + timedelta(days=181); _uzak += timedelta(days=(7 - _uzak.weekday()) % 7)
k, g, _ = ayse.istek("GET", f"/api/veterinerler/uygun?hizmetId=1&tarih={_uzak.isoformat()}"); kontrol("A24 180 günden ileri gün için uygunluk -> 400", k == 400 and "180 gün" in g, f"{k} {g[:80]}")
k, x = randevu(ayse, 1, 1, 1, f"{_uzak.isoformat()}T10:00:00"); kontrol("A25 180 günden ileri randevu -> 400", k == 400 and "180 gün" in str(x), str(x)[:100])
# Hayvan API'si yalnızca giriş yapanın hayvanlarını verir; başkasının hayvanının aşıları "yok" gibi 404 döner (IDOR)
k, g, _ = ayse.istek("GET", "/api/evcil-hayvanlar"); ayse_hayvanlari = sorted(h["id"] for h in json.loads(g)) if k == 200 else []
beklenen = sorted(int(x) for x in sql_deger("""select h."Id" from "EvcilHayvanlar" h join "AspNetUsers" u on u."Id" = h."SahipId" where u."Email" = 'ayse@ornek.com'""").split())
kontrol("A21 hayvan listesi yalnızca kendi hayvanları", k == 200 and ayse_hayvanlari == beklenen, f"{ayse_hayvanlari} {beklenen}")
k, g, _ = ayse.istek("GET", "/api/evcil-hayvanlar/1/asilar"); kontrol("A22 kendi hayvanının aşı takvimi -> 200", k == 200, str(k))
k, g, _ = ayse.istek("GET", "/api/evcil-hayvanlar/3/asilar"); kontrol("A23 başkasının hayvanının aşı takvimi -> 404", k == 404, f"{k} {g[:60]}")

# ---------- B) Onay mekanizması / durum makinesi ----------
k, m = elif_.post(f"/Hekim/Randevu/Onayla/{X}", token_sayfa="/Hekim/Randevu"); kontrol("B1 hekim kendi randevusunu onaylar", "success" in m, m)
k, m = elif_.post(f"/Hekim/Randevu/Onayla/{X}", token_sayfa="/Hekim/Randevu"); kontrol("B2 onaylıyı tekrar onaylama reddedilir", "danger" in m, m)
k, m = elif_.post(f"/Hekim/Randevu/Tamamla/{Y}", token_sayfa="/Hekim/Randevu"); kontrol("B3 Bekliyor -> Tamamlandi reddedilir", "danger" in m, m)
k, m = can.post(f"/Hekim/Randevu/Onayla/{Y}", token_sayfa="/Hekim/Randevu"); kontrol("B4 başka hekim onaylayamaz -> 404", k == 404, str(k))
k, m = mehmet.post(f"/Randevu/Iptal/{Y}", token_sayfa="/Profil"); kontrol("B5 başka üye iptal edemez -> 404", k == 404, str(k))
k, m = ayse.post(f"/Hekim/Randevu/Onayla/{Y}", token_sayfa="/Profil"); kontrol("B6 üye hekim panelinden onaylayamaz", k in (302, 403) and "ErisimEngellendi" not in m, f"{k} {m}")
k, g, _ = ayse.istek("GET", "/Hekim/Randevu"); kontrol("B6b üye /Hekim -> erişim engeli", k == 302, str(k))
k, m = elif_.post(f"/Hekim/Randevu/MuayeneNotu/{Y}", {"RandevuId": Y, "Notlar": "deneme"}, token_sayfa="/Hekim/Randevu"); kontrol("B7 tamamlanmamışa muayene notu yazılamaz", k != 302 or "danger" in m or k == 404, f"{k} {m}")
k, m = elif_.post("/Hekim/Randevu/Reddet", {"Id": Y, "Neden": "  "}, token_sayfa="/Hekim/Randevu"); kontrol("B7b red nedeni boşsa reddedilmez", "danger" in m, m)
k, m = elif_.post("/Hekim/Randevu/Reddet", {"Id": Y, "Neden": "Hekim izinli"}, token_sayfa="/Hekim/Randevu"); kontrol("B8 hekim reddeder", "success" in m, m)
k, x = randevu(ayse, 2, 1, 1, f"{GUN}T10:30:00"); kontrol("B9 reddedilen saat yeniden boşalır -> 201", k == 201, str(x)[:60]); Z = x.get("id") if k == 201 else None
k, m = elif_.post(f"/Hekim/Randevu/Tamamla/{X}", token_sayfa="/Hekim/Randevu"); kontrol("B10a saati gelmemiş onaylı randevu tamamlanamaz", "danger" in m, m)
# Zamanın geçtiğini taklit et: X'i 400 gün geriye taşı, tamamla, not yaz, sonra geri al.
sql(f"""update "Randevular" set "BaslangicZamani" = "BaslangicZamani" - interval '400 days', "BitisZamani" = "BitisZamani" - interval '400 days' where "Id" = {X}""")
k, m = elif_.post(f"/Hekim/Randevu/Tamamla/{X}", token_sayfa="/Hekim/Randevu"); kontrol("B10 saati geçmiş onaylı -> tamamlandı", "success" in m, m)
k, m = elif_.post(f"/Hekim/Randevu/MuayeneNotu/{X}", {"RandevuId": X, "Teshis": "Sağlıklı", "Tedavi": "-", "Notlar": "Genel kontrol normal."}, token_sayfa="/Hekim/Randevu"); kontrol("B11 tamamlanana muayene notu yazılır", k == 302 and "danger" not in m, f"{k} {m}")
sql(f"""update "Randevular" set "BaslangicZamani" = "BaslangicZamani" + interval '400 days', "BitisZamani" = "BitisZamani" + interval '400 days' where "Id" = {X}""")
k, m = can.post(f"/Hekim/Randevu/MuayeneNotu/{X}", {"RandevuId": X, "Notlar": "x"}, token_sayfa="/Hekim/Randevu"); kontrol("B12 başka hekim not yazamaz -> 404", k == 404, str(k))
k, x = randevu(ayse, 2, 1, 1, f"{GUN}T10:00:00"); kontrol("B13 tamamlanan randevunun saati dolu kalır -> 400", k == 400, str(x)[:80])

# ---------- C) Üye düzenleme / iptal ----------
k, m = ayse.post(f"/Randevu/Duzenle/{Z}", {"Id": Z, "EvcilHayvanId": 2, "HizmetId": 1, "Tarih": GUN, "VeterinerId": 1, "Saat": "10:30", "SahipNotu": "aynı saat"}, token_sayfa="/Profil")
kontrol("C1 kendi saatine düzenleme kendisiyle çakışmaz", k == 302 and "danger" not in m, f"{k} {m}")
k, m = ayse.post(f"/Randevu/Duzenle/{Z}", {"Id": Z, "EvcilHayvanId": 2, "HizmetId": 1, "Tarih": GUN, "VeterinerId": 1, "Saat": "10:15"}, token_sayfa="/Profil")
kontrol("C2 düzenlemede çakışma uyarısı", k == 200 and "form-hatasi" in m, f"{k} {m}")
k, m = ayse.post(f"/Randevu/Duzenle/{X}", {"Id": X, "EvcilHayvanId": 1, "HizmetId": 1, "Tarih": GUN, "VeterinerId": 1, "Saat": "13:00"}, token_sayfa="/Profil")
kontrol("C3 tamamlanmış randevu düzenlenemez", not (k == 302 and "success" in m), f"{k} {m}")
k, m = ayse.post(f"/Randevu/Iptal/{X}", token_sayfa="/Profil"); kontrol("C4 tamamlanmış randevu iptal edilemez", "danger" in m, m)
sql(f"""update "Randevular" set "BaslangicZamani" = "BaslangicZamani" - interval '400 days', "BitisZamani" = "BitisZamani" - interval '400 days' where "Id" = {Z}""")
k, _, h = ayse.istek("GET", f"/Randevu/Duzenle/{Z}"); kontrol("C4b saati geçmiş bekleyen randevu düzenlenemez -> detaya döner", k == 302 and f"/Randevu/Detay/{Z}" in (h.get("Location") or ""), str(k))
sql(f"""update "Randevular" set "BaslangicZamani" = "BaslangicZamani" + interval '400 days', "BitisZamani" = "BitisZamani" + interval '400 days' where "Id" = {Z}""")
k, m = ayse.post(f"/Randevu/Iptal/{Z}", token_sayfa="/Profil"); kontrol("C5 bekleyen randevu iptal edilir", "success" in m, m)
# Formda "Id" alanı varken 404 dönen POST: hata sayfası durum kodunu formdaki Id'den almamalı
k, m = mehmet.post("/EvcilHayvan/Duzenle/1", {"Id": 1, "Ad": "Ele geçti", "Tur": "Kedi", "DogumTarihi": "2020-01-01"}, token_sayfa="/Profil")
kontrol("C6 başkasının hayvanını düzenleme POST -> geçerli 404", k == 404, str(k))

# ---------- D) Admin ----------
k, m = admin.post("/Admin/Hizmet/Sil/1", token_sayfa="/Admin/Hizmet"); kontrol("D1 randevusu olan hizmet silinemez (500 değil, mesaj)", k == 302 and "danger" in m, f"{k} {m}")
k, m = admin.post("/Admin/Veteriner/Sil/1", token_sayfa="/Admin/Veteriner"); kontrol("D2 randevusu olan hekim silinemez (500 değil, mesaj)", k == 302 and "danger" in m, f"{k} {m}")
# Hekim 1'in ileri tarihli bekleyen randevusu varken (W) pasif yapılamaz; formdaki diğer alanlar mevcut değerleriyle gönderilir
k, x = randevu(ayse, 2, 1, 1, f"{GUN}T14:00:00"); W = x.get("id") if k == 201 else None
elif_form = {"Id": 1, "AdSoyad": sql_deger('select "AdSoyad" from "Veterinerler" where "Id"=1'), "Unvan": sql_deger('select coalesce("Unvan",\'\') from "Veterinerler" where "Id"=1'),
             "Telefon": sql_deger('select coalesce("Telefon",\'\') from "Veterinerler" where "Id"=1'), "Aktif": "false",
             "UzmanlikIdleri": sql_deger('select "UzmanliklarId" from "VeterinerUzmanliklari" where "VeterinerlerId"=1').split(),
             "HizmetIdleri": sql_deger('select "HizmetlerId" from "VeterinerHizmetleri" where "VeterinerlerId"=1').split()}
k, m = admin.post("/Admin/Veteriner/Duzenle/1", elif_form, token_sayfa="/Admin/Veteriner")
kontrol("D2b ileri tarihli randevusu olan hekim pasif yapılamaz, uyarıda sayı var", k == 200 and "ileri tarihli" in m and re.search(r"\d+ bekleyen", m) is not None and sql_deger('select "Aktif" from "Veterinerler" where "Id"=1') == "t", f"{k} {m}")
# İçinde ileri tarihli randevu (W, Pazartesi 14:00) olan müsaitlik aralığı silinemez; boş aralık silinir
ARALIK = sql_deger('select "Id" from "VeterinerMusaitlikleri" where "VeterinerId" = 1 and "Gun" = 1 and "BaslangicSaati" <= \'14:00\' and "BitisSaati" > \'14:00\'')
k, m = admin.post(f"/Admin/Veteriner/MusaitlikSil?veterinerId=1&musaitlikId={ARALIK}", token_sayfa="/Admin/Veteriner")
kontrol("D2c içinde ileri tarihli randevu olan müsaitlik silinemez", "danger" in m and "ileri tarihli" in m and sql_deger(f'select count(*) from "VeterinerMusaitlikleri" where "Id" = {ARALIK}') == "1", f"{k} {m}")
MUS_SAYISI = lambda: sql_deger('select count(*) from "VeterinerMusaitlikleri" where "VeterinerId" = 1'); once = MUS_SAYISI()
k, m = admin.post("/Admin/Veteriner/MusaitlikEkle", {"VeterinerId": 1, "Gun": 0, "BaslangicSaati": "10:00", "BitisSaati": "12:00"}, token_sayfa="/Admin/Veteriner")
kontrol("D2k klinik kapalıyken (Pazar) müsaitlik eklenemez", "danger" in m and "kapalı" in m and MUS_SAYISI() == once, m)
k, m = admin.post("/Admin/Veteriner/MusaitlikEkle", {"VeterinerId": 1, "Gun": 6, "BaslangicSaati": "16:00", "BitisSaati": "18:00"}, token_sayfa="/Admin/Veteriner")
kontrol("D2l klinik saatlerinin tamamen dışındaki müsaitlik eklenemez (Cumartesi 16:00 kapanış)", "danger" in m and "arası açık" in m and MUS_SAYISI() == once, m)
k, m = admin.post("/Admin/Veteriner/MusaitlikEkle", {"VeterinerId": 1, "Gun": 6, "BaslangicSaati": "09:00", "BitisSaati": "11:00"}, token_sayfa="/Admin/Veteriner")
BOS = sql_deger('select "Id" from "VeterinerMusaitlikleri" where "VeterinerId" = 1 and "Gun" = 6 and "BaslangicSaati" = \'09:00\'')
k, m = admin.post(f"/Admin/Veteriner/MusaitlikSil?veterinerId=1&musaitlikId={BOS}", token_sayfa="/Admin/Veteriner")
kontrol("D2d randevusu olmayan müsaitlik aralığı silinir", BOS != "" and "success" in m and sql_deger(f'select count(*) from "VeterinerMusaitlikleri" where "Id" = {BOS}') == "0", f"{k} {m}")
# Hekimden ileri tarihli randevusu (W, Genel Muayene) olan hizmet çıkarılamaz; randevusu olmayan hizmet çıkarılabilir
form = dict(elif_form, Aktif="true", HizmetIdleri=[h for h in elif_form["HizmetIdleri"] if h != "1"])
k, m = admin.post("/Admin/Veteriner/Duzenle/1", form, token_sayfa="/Admin/Veteriner")
kontrol("D2e ileri tarihli randevusu olan hizmet hekimden çıkarılamaz, uyarıda sayı var", k == 200 and "Genel Muayene" in m and re.search(r"\d+ bekleyen", m) is not None
        and sql_deger('select count(*) from "VeterinerHizmetleri" where "VeterinerlerId"=1 and "HizmetlerId"=1') == "1", f"{k} {m}")
BOS_HIZMET = sql_deger('''select vh."HizmetlerId" from "VeterinerHizmetleri" vh where vh."VeterinerlerId"=1 and not exists (select 1 from "Randevular" r
    where r."VeterinerId"=1 and r."HizmetId"=vh."HizmetlerId" and r."BaslangicZamani" > now() and r."Durum" in (0,1)) order by 1 limit 1''')
form = dict(elif_form, Aktif="true", HizmetIdleri=[h for h in elif_form["HizmetIdleri"] if h != BOS_HIZMET])
k, m = admin.post("/Admin/Veteriner/Duzenle/1", form, token_sayfa="/Admin/Veteriner")
kontrol("D2f randevusu olmayan hizmet hekimden çıkarılır", BOS_HIZMET != "" and k == 302 and sql_deger(f'select count(*) from "VeterinerHizmetleri" where "VeterinerlerId"=1 and "HizmetlerId"={BOS_HIZMET or 0}') == "0", f"{k} {BOS_HIZMET} {m}")
form = dict(elif_form, Aktif="true"); form.pop("HizmetIdleri")
k, m = admin.post("/Admin/Veteriner/Duzenle/1", form, token_sayfa="/Admin/Veteriner")
kontrol("D2j aktif hekimin bütün hizmetleri kaldırılamaz (en az bir hizmet)", k == 200 and "en az bir hizmet" in m
        and sql_deger('select count(*) from "VeterinerHizmetleri" where "VeterinerlerId"=1') != "0", f"{k} {m}")
admin.post("/Admin/Veteriner/Duzenle/1", dict(elif_form, Aktif="true"), token_sayfa="/Admin/Veteriner")   # eski hâline getir
# Klinik saatleri: W (Pazartesi 14:00) dışarıda kalacak şekilde gün kapatılamaz / saat daraltılamaz
def klinik_formu(pazartesi_kapanis="18:00", pazartesi_kapali=False):
    f = {"Ad": sql_deger('select "Ad" from "Klinikler"'), "Adres": sql_deger('select coalesce("Adres",\'\') from "Klinikler"'),
         "Telefon": sql_deger('select coalesce("Telefon",\'\') from "Klinikler"')}
    for i, gun in enumerate([1, 2, 3, 4, 5, 6, 0]):
        ac, kap, kapali = sql_deger(f'select to_char("AcilisSaati",\'HH24:MI\'), to_char("KapanisSaati",\'HH24:MI\'), "Kapali" from "CalismaSaatleri" where "Gun"={gun}').split("|")
        if gun == 1: kap, kapali = pazartesi_kapanis, "t" if pazartesi_kapali else "f"
        f.update({f"Saatler[{i}].Gun": gun, f"Saatler[{i}].AcilisSaati": ac, f"Saatler[{i}].KapanisSaati": kap, f"Saatler[{i}].Kapali": "true" if kapali == "t" else "false"})
    return f
PZT_SAAT = lambda: sql_deger('select to_char("KapanisSaati",\'HH24:MI\') || "Kapali"::text from "CalismaSaatleri" where "Gun"=1')
once = PZT_SAAT()
k, m = admin.post("/Admin/Klinik", klinik_formu(pazartesi_kapali=True), token_sayfa="/Admin/Klinik")
kontrol("D2g ileri tarihli randevusu olan gün kapatılamaz, uyarıda sayı var", k == 200 and re.search(r"\d+ bekleyen", m) is not None and "Pazartesi" in m and PZT_SAAT() == once, f"{k} {m}")
k, m = admin.post("/Admin/Klinik", klinik_formu(pazartesi_kapanis="13:00"), token_sayfa="/Admin/Klinik")
kontrol("D2h randevuyu dışarıda bırakan saat daraltması engellenir", k == 200 and re.search(r"\d+ bekleyen", m) is not None and PZT_SAAT() == once, f"{k} {m}")
k, m = admin.post("/Admin/Klinik", klinik_formu(), token_sayfa="/Admin/Klinik")
kontrol("D2i saatler değişmeden kaydedilir", k == 302 and "success" in m and PZT_SAAT() == once, f"{k} {m}")
k, m = admin.post(f"/Admin/Randevu/Onayla/{Z}", token_sayfa="/Admin/Randevu"); kontrol("D3 iptal edilmiş randevu onaylanamaz", "danger" in m, m)
k, g, _ = admin.istek("GET", f"/api/raporlar/hizmet-ozeti?baslangic={GUN}&bitis={GUN}")
r = json.loads(g); gm = next((s for s in r if s["hizmetId"] == 1), {})
kontrol("D4 rapor: test günü Genel Muayene 1 tamamlanan, ciro 600 (red/iptal sayılmaz)", gm.get("tamamlananSayisi") == 1 and float(gm.get("ciro", 0)) == 600.0, str(gm))
kontrol("D4a rapor: ortalama ücret (Average) 600, farklı hayvan (Distinct) 2 — X ve W", float(gm.get("ortalamaUcret", 0)) == 600.0 and gm.get("farkliHayvanSayisi") == 2, str(gm))
k, g, _ = admin.istek("GET", f"/api/raporlar/hekim-ozeti?baslangic={GUN}&bitis={GUN}")
r = json.loads(g); ek = next((s for s in r if s["veterinerId"] == 1), {})
kontrol("D4b hekim raporu: Elif Kaya 1 tamamlanan, ciro 600, süre dolu", ek.get("tamamlananSayisi") == 1 and float(ek.get("ciro", 0)) == 600.0 and ek.get("toplamDakika", 0) >= 30, str(ek))
k, g, _ = ayse.istek("GET", f"/api/raporlar/hekim-ozeti?baslangic={GUN}&bitis={GUN}"); kontrol("D4c üye hekim raporunu göremez -> 403", k == 403, str(k))
anonim = urllib.request.build_opener(NoRedirect)
try: anonim.open(B + f"/api/raporlar/hekim-ozeti?baslangic={GUN}&bitis={GUN}"); k = 200
except urllib.error.HTTPError as h: k = h.code
kontrol("D4d girişsiz hekim raporu -> 401", k == 401, str(k))
k, g, _ = admin.istek("GET", "/api/raporlar/hizmet-ozeti?baslangic=2026-12-31&bitis=2026-12-01"); kontrol("D5 ters tarih aralığı -> 400", k == 400, str(k))
for yol, beklenen in [("/Admin/Randevu?sayfa=999", "sayfa"), ("/Admin/Randevu?sayfa=-3", "randevu"), ("/Admin/Randevu?durum=Bekliyor&sayfa=2", "randevu")]:
    k, g, _ = admin.istek("GET", yol); kontrol(f"E sayfalama {yol} -> 200", k == 200 and beklenen in g, str(k))
k, g, _ = ayse.istek("GET", "/Randevu?sayfa=abc"); kontrol("E sayfalama bozuk ?sayfa=abc -> 200 (ilk sayfa)", k == 200, str(k))
k, m = admin.post(f"/Admin/Randevu/Sil/{Z}", token_sayfa="/Admin/Randevu"); kontrol("D6 admin randevuyu kalıcı siler", k == 302 and "danger" not in m, f"{k} {m}")
k, m = admin.post(f"/Admin/Randevu/Sil/{X}", token_sayfa="/Admin/Randevu")
kontrol("D6b tamamlanmış randevu (muayene geçmişi) kalıcı silinemez", "danger" in m and sql_deger(f'select count(*) from "Randevular" where "Id" = {X}') == "1", f"{k} {m}")

# ---------- G) Hayvan silme: muayene geçmişi olan hayvan silinmez ----------
# Kendi geçici hayvanımız: geçmiş tarihli TAMAMLANMIŞ bir randevu SQL ile verilir (geçmişe randevu formdan alınamaz).
k, m = mehmet.post("/EvcilHayvan/Ekle", {"Ad": "Silme Testi", "Tur": "Kedi", "DogumTarihi": "2022-01-01"}, token_sayfa="/Profil")
GH = sql_deger('select max(h."Id") from "EvcilHayvanlar" h join "AspNetUsers" u on u."Id" = h."SahipId" where u."Email" = \'mehmet@ornek.com\' and h."Ad" = \'Silme Testi\'')
kontrol("G0 test hayvanı eklendi", GH != "", f"{k} {m}")
sql(f"""insert into "Randevular" ("EvcilHayvanId", "HizmetId", "VeterinerId", "BaslangicZamani", "BitisZamani", "SureDakika", "Ucret", "Durum", "OlusturmaZamani")
        values ({GH}, 1, 1, now() - interval '30 days', now() - interval '30 days' + interval '30 minutes', 30, 600, 3, now() - interval '33 days')""")
k, m = mehmet.post(f"/EvcilHayvan/Sil/{GH}", token_sayfa="/Profil")
kontrol("G1 tamamlanmış randevusu olan hayvan silinmez (mesaj, kayıt duruyor)", "danger" in m and "muayene geçmişi" in m and sql_deger(f'select count(*) from "EvcilHayvanlar" where "Id" = {GH}') == "1", f"{k} {m}")
sql(f'update "Randevular" set "Durum" = 4 where "EvcilHayvanId" = {GH}')
k, m = mehmet.post(f"/EvcilHayvan/Sil/{GH}", token_sayfa="/Profil")
kontrol("G2 yalnızca iptal edilmiş randevusu olan hayvan silinir (randevusu da gider)", "success" in m and sql_deger(f'select count(*) from "EvcilHayvanlar" where "Id" = {GH}') == "0" and sql_deger(f'select count(*) from "Randevular" where "EvcilHayvanId" = {GH}') == "0", f"{k} {m}")

# ---------- F) Aşı kaydı: üye yalnızca kendi eklediğini yönetir ----------
DUN_ISO = (date.today() - timedelta(days=1)).isoformat()
PAMUK_DOGUM = sql_deger('select "DogumTarihi" from "EvcilHayvanlar" where "Id" = 1')
DOGUMDAN_ONCE = (date.fromisoformat(PAMUK_DOGUM) - timedelta(days=1)).isoformat()
asi_sayisi = sql_deger('select count(*) from "AsiKayitlari" where "EvcilHayvanId" = 1')
k, m = ayse.post("/AsiKaydi/Ekle", {"EvcilHayvanId": 1, "AsiAdi": "Erken Aşı", "YapildigiTarih": DOGUMDAN_ONCE}, token_sayfa="/Profil")
kontrol("F0 doğum tarihinden önceki aşı kaydı eklenemez", k == 200 and "doğum tarihinden" in m and sql_deger('select count(*) from "AsiKayitlari" where "EvcilHayvanId" = 1') == asi_sayisi, f"{k} {m}")
ILK_ASI = sql_deger('select min("YapildigiTarih") from "EvcilHayvanlar" h join "AsiKayitlari" a on a."EvcilHayvanId" = h."Id" where h."Id" = 1')
pamuk = {"Id": 1, "Ad": sql_deger('select "Ad" from "EvcilHayvanlar" where "Id" = 1'), "Tur": sql_deger('select "Tur" from "EvcilHayvanlar" where "Id" = 1'),
         "Irk": sql_deger('select coalesce("Irk",\'\') from "EvcilHayvanlar" where "Id" = 1'), "Kilo": sql_deger('select coalesce("Kilo"::text,\'\') from "EvcilHayvanlar" where "Id" = 1'),
         "DogumTarihi": (date.fromisoformat(ILK_ASI) + timedelta(days=1)).isoformat()}
k, m = ayse.post("/EvcilHayvan/Duzenle/1", pamuk, token_sayfa="/Profil")
kontrol("F0b doğum tarihi ilk aşı kaydından sonraya alınamaz", k == 200 and "aşı kaydı var" in m and sql_deger('select "DogumTarihi" from "EvcilHayvanlar" where "Id" = 1') == PAMUK_DOGUM, f"{k} {m}")
k, m = ayse.post("/AsiKaydi/Ekle", {"EvcilHayvanId": 1, "AsiAdi": "Test Aşısı", "YapildigiTarih": DUN_ISO}, token_sayfa="/Profil")
KENDI = sql_deger('select max(a."Id") from "AsiKayitlari" a join "AspNetUsers" u on u."Id" = a."EkleyenKullaniciId" where u."Email" = \'ayse@ornek.com\'')
kontrol("F1 üyenin eklediği aşı kaydına ekleyen yazılır", k == 302 and KENDI != "", f"{k} {m} id={KENDI}")
KLINIK = sql_deger('select min("Id") from "AsiKayitlari" where "EvcilHayvanId" = 1 and "EkleyenKullaniciId" is null')
k, _, _ = ayse.istek("GET", f"/AsiKaydi/Duzenle/{KENDI}"); kontrol("F2 üye kendi eklediği kaydı düzenleme formunu açar", k == 200, str(k))
k, m = ayse.post(f"/AsiKaydi/Duzenle/{KENDI}", {"Id": KENDI, "EvcilHayvanId": 1, "AsiAdi": "Test Aşısı", "YapildigiTarih": DUN_ISO, "Notlar": "düzenlendi"}, token_sayfa="/Profil")
kontrol("F3 üye kendi kaydını düzenler", k == 302 and sql_deger(f'select "Notlar" from "AsiKayitlari" where "Id" = {KENDI}') == "düzenlendi", f"{k} {m}")
if KLINIK:
    k, _, _ = ayse.istek("GET", f"/AsiKaydi/Duzenle/{KLINIK}"); kontrol("F4 klinik/hekim kaydının düzenleme formu üyeye 404", k == 404, str(k))
    k, m = ayse.post(f"/AsiKaydi/Duzenle/{KLINIK}", {"Id": KLINIK, "EvcilHayvanId": 1, "AsiAdi": "Değişti", "YapildigiTarih": DUN_ISO}, token_sayfa="/Profil")
    kontrol("F5 klinik kaydını adresten POST ile düzenleme -> 404, değişmez", k == 404 and sql_deger(f'select "AsiAdi" from "AsiKayitlari" where "Id" = {KLINIK}') != "Değişti", str(k))
    k, m = ayse.post(f"/AsiKaydi/Sil/{KLINIK}", token_sayfa="/Profil"); kontrol("F6 klinik kaydını silme -> 404, kayıt duruyor", k == 404 and sql_deger(f'select count(*) from "AsiKayitlari" where "Id" = {KLINIK}') == "1", str(k))
    _, g, _ = ayse.istek("GET", "/EvcilHayvan/Detay/1")
    kontrol("F7 detayda klinik kaydında düğme yok, kendi kaydında var", f'/AsiKaydi/Duzenle/{KLINIK}"' not in g and f'/AsiKaydi/Duzenle/{KENDI}"' in g and "Klinik kaydı" in g)
    k, _, _ = elif_.istek("GET", f"/AsiKaydi/Duzenle/{KLINIK}"); kontrol("F8 hekim klinik kaydını da yönetebilir", k == 200, str(k))
# Aşı adı silme onayındaki JavaScript dizesine güvenli yazılmalı: tırnak dizeyi kapatıp kod çalıştıramaz
ayse.post(f"/AsiKaydi/Duzenle/{KENDI}", {"Id": KENDI, "EvcilHayvanId": 1, "AsiAdi": "Kuduz');alert(1);//", "YapildigiTarih": DUN_ISO}, token_sayfa="/Profil")
_, g, _ = ayse.istek("GET", "/EvcilHayvan/Detay/1")
kontrol("F8b aşı adındaki tırnak silme onayındaki JavaScript'i bozamaz (XSS)", "confirm('Kuduz&#x27;" not in g and "confirm('Kuduz\\u0027);alert(1)" in g,
        re.search(r"confirm\('Kuduz[^\"]*", g).group(0) if re.search(r"confirm\('Kuduz[^\"]*", g) else "")
k, m = ayse.post(f"/AsiKaydi/Sil/{KENDI}", token_sayfa="/Profil"); kontrol("F9 üye kendi kaydını siler", k == 302 and sql_deger(f'select count(*) from "AsiKayitlari" where "Id" = {KENDI}') == "0", f"{k} {m}")

# ---------- H) MCP randevu_olustur: aynı adlı iki hayvan varsa seçmez, sorar ----------
for tur in ("Kedi", "Köpek"):
    mehmet.post("/EvcilHayvan/Ekle", {"Ad": "İkiz", "Tur": tur, "DogumTarihi": "2021-05-05"}, token_sayfa="/Profil")
mehmet.istek("POST", "/Profil/AnahtarUret", form={"Ad": "uç test", "__RequestVerificationToken": mehmet.token("/Profil")})
_, g, _ = mehmet.istek("GET", "/Profil"); ANAHTAR = (re.search(r"vk_[A-Za-z0-9_-]{20,}", g) or [""])[0]
def mcp_istek(metot, param=None, anahtar=None):
    """MCP ucuna JSON-RPC isteği; (HTTP kodu, result) döner. anahtar="" gönderilirse Authorization başlığı eklenmez."""
    anahtar = ANAHTAR if anahtar is None else anahtar
    bas = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
    if anahtar: bas["Authorization"] = "Bearer " + anahtar
    govde = json.dumps({"jsonrpc": "2.0", "id": 1, "method": metot, "params": param or {}}).encode()
    try:
        with urllib.request.urlopen(urllib.request.Request(B + "/mcp", method="POST", data=govde, headers=bas)) as c: t = c.read().decode()
    except urllib.error.HTTPError as h: return h.code, {}
    veri = [l[5:] for l in t.splitlines() if l.startswith("data:")]
    return 200, json.loads(veri[-1] if veri else t).get("result", {})
def mcp_arac(ad, arg):
    return " ".join(x.get("text", "") for x in mcp_istek("tools/call", {"name": ad, "arguments": arg})[1].get("content", []))
once = sql_deger('select count(*) from "Randevular"')
cevap = mcp_arac("randevu_olustur", {"hayvanAdi": "İkiz", "hizmetId": 1, "veterinerId": 1, "tarih": GUN, "saat": "15:00"})
kontrol("H1 MCP: aynı adlı iki hayvan varsa türleriyle listeler, randevu açmaz", "Kedi" in cevap and "Köpek" in cevap and "tur" in cevap and sql_deger('select count(*) from "Randevular"') == once, cevap[:160])
cevap = mcp_arac("randevu_olustur", {"hayvanAdi": "İkiz", "tur": "kedi", "hizmetId": 1, "veterinerId": 1, "tarih": PAZAR, "saat": "15:00"})
kontrol("H2 MCP: tür verilince o hayvan seçilir (Pazar kapalı olduğu için randevu reddi gelir)", "oluşturulamadı" in cevap and sql_deger('select count(*) from "Randevular"') == once, cevap[:160])
# ÖDEV 6: en az üç araç, biri yazan; uç korumalı; herkes yalnızca kendi verisini görür; kurallar REST API ile aynı
_, r = mcp_istek("tools/list"); araclar = {a["name"]: a for a in r.get("tools", [])}
yazan = [ad for ad, a in araclar.items() if not a.get("annotations", {}).get("readOnlyHint")]
kontrol("H3 MCP: ödevdeki üç araç listede, veri yazan araç randevu_olustur", {"uygun_saatler", "asi_takvimi", "randevu_olustur"} <= set(araclar) and yazan == ["randevu_olustur"], f"{sorted(araclar)} yazan={yazan}")
kodlar = mcp_istek("tools/list", anahtar="")[0], mcp_istek("tools/list", anahtar="vk_" + "x" * 43)[0]
kontrol("H4 MCP: anahtarsız ve geçersiz anahtarlı istek -> 401", kodlar == (401, 401), str(kodlar))
kendi, baskasi = mcp_arac("asi_takvimi", {"hayvanAdi": "Kehribar"}), mcp_arac("asi_takvimi", {"hayvanAdi": "Lokum"})
kontrol("H5 MCP: kendi hayvanının aşıları gelir, başkasınınki bulunamaz", "Kehribar" in kendi and "bulunamadı" not in kendi and "bulunamadı" in baskasi, f"{kendi[:60]} | {baskasi[:60]}")
for ad, gun in (("Uç Geciken", -10), ("Uç Sıradaki", 20)):
    sql(f"""insert into "AsiKayitlari" ("EvcilHayvanId", "AsiAdi", "YapildigiTarih", "SonrakiDozTarihi") values (3, '{ad}', '{date.today() - timedelta(days=60)}', '{date.today() + timedelta(days=gun)}')""")
ozet = mcp_arac("asi_takvimi", {"hayvanAdi": "Kehribar"}).split("Ayrıntı")[0]
kontrol("H5b MCP: geciken aşı varken sıradaki aşı da söylenir", "Uç Geciken GECİKTİ" in ozet and "Bir sonraki aşı Uç Sıradaki" in ozet and "20 gün sonra" in ozet, ozet[:200])
sql("""delete from "AsiKayitlari" where "AsiAdi" like 'Uç %'""")
cevap = mcp_arac("uygun_saatler", {"hizmetId": 1, "tarih": GUN}); _, g, _ = mehmet.istek("GET", f"/api/veterinerler/uygun?hizmetId=1&tarih={GUN}")
kontrol("H6 MCP: uygun_saatler REST API ile aynı listeyi döner", json.loads(cevap[cevap.index("\n"):]) == json.loads(g), cevap[:80])
talep = {"hayvanAdi": "Kehribar", "hizmetId": 1, "veterinerId": 1, "tarih": GUN, "saat": "16:00"}
cevap = mcp_arac("randevu_olustur", talep); MR = (re.search(r"#(\d+)", cevap) or [None, ""])[1]
kontrol("H7 MCP: randevu 'Bekliyor' durumunda oluşur", MR != "" and sql_deger(f'select "Durum" from "Randevular" where "Id" = {MR or 0}') == "0", cevap[:120])
cevap = mcp_arac("randevu_olustur", talep); kontrol("H8 MCP: dolu saatte randevu açılmaz, çakışma nedeni yazılır", "oluşturulamadı" in cevap and "16:00" in cevap and "başka" in cevap, cevap[:120])
if MR: sql(f'delete from "Randevular" where "Id" = {MR}')
AID = sql_deger("""select max("Id") from "McpErisimAnahtarlari" where "Ad" = 'uç test'""")
sql(f"""update "McpErisimAnahtarlari" set "SonKullanimZamani" = '{datetime.now() - timedelta(seconds=10)}' where "Id" = {AID}"""); yakin = sql_deger(f'select "SonKullanimZamani" from "McpErisimAnahtarlari" where "Id" = {AID}')
mcp_istek("tools/list"); ayni = sql_deger(f'select "SonKullanimZamani" from "McpErisimAnahtarlari" where "Id" = {AID}') == yakin
sql(f"""update "McpErisimAnahtarlari" set "SonKullanimZamani" = '{datetime.now() - timedelta(minutes=5)}' where "Id" = {AID}"""); eski = sql_deger(f'select "SonKullanimZamani" from "McpErisimAnahtarlari" where "Id" = {AID}')
mcp_istek("tools/list"); guncel = sql_deger(f'select "SonKullanimZamani" from "McpErisimAnahtarlari" where "Id" = {AID}') > eski
kontrol("H8b MCP: anahtarın son kullanım zamanı her istekte değil, dakikada en fazla bir kez yazılır", ayni and guncel, f"ayni={ayni} guncel={guncel}")
mehmet.post(f"/Profil/AnahtarIptal/{AID}"); k = mcp_istek("tools/list")[0]; kontrol("H9 MCP: iptal edilen anahtar -> 401", k == 401, str(k))
sql('''delete from "EvcilHayvanlar" where "Ad" = 'İkiz' and "SahipId" = (select "Id" from "AspNetUsers" where "Email" = 'mehmet@ornek.com')''')
sql("""delete from "McpErisimAnahtarlari" where "Ad" = 'uç test'""")

# temizlik: test randevularını sil (X tamamlandı, Y reddedildi)
for rid in (Y, W):
    if rid: admin.post(f"/Admin/Randevu/Sil/{rid}", token_sayfa="/Admin/Randevu")
if X:   # tamamlanmış randevu arayüzden silinemediği için doğrudan SQL ile (muayene notu cascade ile gider)
    sql(f'delete from "Randevular" where "Id" = {X}')

gecen = sum(1 for _, k in sonuclar if k)
print(f"\nTOPLAM: {gecen}/{len(sonuclar)} geçti")
sys.exit(0 if gecen == len(sonuclar) else 1)
