// ==================================================================
// Pati Veteriner Kliniği: her sayfada yüklenen ortak betikler.
// Animasyonların görünümü site.css içinde. Burada sadece sınıf ekleyen ve
// CSS değişkeni yazan küçük kodlar var. Kütüphane kullanılmadı (jQuery de gerekmiyor).
//
// Kullanıcı "hareketi azalt" ayarını açtıysa (prefers-reduced-motion) hiçbir animasyon kurulmaz,
// içerik son hâliyle görünür. Fareye bağlı efektler (ışık, eğilme, mıknatıs) dokunmatik ekranda kurulmaz.
// ==================================================================
var hareketIstemiyor = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
var fareVar = window.matchMedia('(hover: hover) and (pointer: fine)').matches;

// ------------------------------------------------------------------
// Kaydırınca belirme
// "belir" sınıfı olan bölümler ekrana girince "gorundu" sınıfını alır.
// IntersectionObserver kullanıyoruz, çünkü kaydırma olayını her pikselde dinlemek yerine tarayıcı
// öğe görünür olduğunda bize bir kez haber veriyor. Bu daha hızlı.
// ------------------------------------------------------------------
(function () {
    var hedefler = document.querySelectorAll('.belir');
    if (hedefler.length === 0) return;
    if (hareketIstemiyor || !('IntersectionObserver' in window)) {
        hedefler.forEach(function (h) { h.classList.add('gorundu'); });
        return;
    }
    var gozlemci = new IntersectionObserver(function (girdiler) {
        girdiler.forEach(function (girdi) {
            if (!girdi.isIntersecting) return;
            girdi.target.classList.add('gorundu');
            gozlemci.unobserve(girdi.target);      // bir kez yeterli
        });
    }, { threshold: 0.15, rootMargin: '0px 0px -8% 0px' });
    hedefler.forEach(function (h) { gozlemci.observe(h); });
})();

// ------------------------------------------------------------------
// Sıra numaraları: listelerdeki öğelere --i yazılır, CSS gecikmeyi buna göre hesaplar
// (örneğin animation-delay = --i x 45ms). En fazla 12, uzun listelerde son satır da çabuk gelsin.
// ------------------------------------------------------------------
document.querySelectorAll('.sirali, .randevu-tablosu tbody, .hayvan-izgara, .asi-cizelgesi').forEach(function (liste) {
    Array.prototype.forEach.call(liste.children, function (cocuk, i) {
        cocuk.style.setProperty('--i', Math.min(i, 12));
    });
});

// ------------------------------------------------------------------
// Üst bar: sayfa kaydırılınca altına ince bir gölge eklenir (.golgeli).
// ------------------------------------------------------------------
(function () {
    var bar = document.querySelector('.ust-bar');
    if (!bar) return;
    function bak() { bar.classList.toggle('golgeli', window.scrollY > 8); }
    bak();
    window.addEventListener('scroll', bak, { passive: true });
})();

// ------------------------------------------------------------------
// Kayan gösterge: üst menüde aktif bağlantının arkasındaki beyaz arka plan.
// Fare bir bağlantının üzerine gelince oraya kayar, çıkınca aktif bağlantıya döner.
// Konum bağlantının offsetLeft ve offsetWidth değerinden alınır, hareketi CSS transition yapar.
// ------------------------------------------------------------------
function gostergeyiTasi(gosterge, hedef) {
    if (!hedef) { gosterge.classList.remove('hazir'); return; }
    gosterge.style.width = hedef.offsetWidth + 'px';
    gosterge.style.height = hedef.offsetHeight + 'px';
    gosterge.style.transform = 'translate(' + hedef.offsetLeft + 'px,' + hedef.offsetTop + 'px)';
    gosterge.classList.add('hazir');
}
(function () {
    var menu = document.querySelector('.ust-bar .navbar-nav');
    if (!menu || !window.matchMedia('(min-width: 992px)').matches) return;
    var g = document.createElement('span'); g.className = 'nav-gosterge'; g.setAttribute('aria-hidden', 'true');
    menu.prepend(g);
    var aktif = function () { return menu.querySelector('.nav-link.aktif'); };
    // Yazı tipi yüklenince genişlikler değişiyor, bu yüzden fontlar hazır olunca tekrar ölçülür
    gostergeyiTasi(g, aktif());
    if (document.fonts) document.fonts.ready.then(function () { gostergeyiTasi(g, aktif()); });
    menu.addEventListener('mouseover', function (e) { var a = e.target.closest('.nav-link'); if (a) gostergeyiTasi(g, a); });
    menu.addEventListener('mouseleave', function () { gostergeyiTasi(g, aktif()); });
    window.addEventListener('resize', function () { gostergeyiTasi(g, aktif()); });
})();

// Durum filtresi (Views/Shared/_DurumFiltresi): seçili düğmenin arkasındaki koyu arka plan fareyle kayar.
// Tıklanınca sayfa değişir, View Transitions destekleyen tarayıcıda geçiş yumuşak olur.
document.querySelectorAll('.filtre-cipleri').forEach(function (kap) {
    var g = document.createElement('span'); g.className = 'filtre-gosterge'; g.setAttribute('aria-hidden', 'true');
    kap.prepend(g); kap.classList.add('kayan');
    var secili = function () { return kap.querySelector('a[aria-current="page"]'); };
    function tasi(hedef) {
        gostergeyiTasi(g, hedef);
        kap.querySelectorAll('a').forEach(function (a) { a.classList.toggle('gosterge-ustunde', a === hedef); });
    }
    tasi(secili());
    if (document.fonts) document.fonts.ready.then(function () { tasi(secili()); });
    kap.addEventListener('mouseover', function (e) { var a = e.target.closest('a'); if (a) tasi(a); });
    kap.addEventListener('mouseleave', function () { tasi(secili()); });
});

// ------------------------------------------------------------------
// Başlık animasyonu: ana sayfadaki selam harf harf, diğer sayfa başlıkları kelime kelime
// bulanıktan netleşir. Ekran okuyucu parçaları değil, başlığın tamamını (aria-label) okur.
// ------------------------------------------------------------------
function parcala(el, harfHarf) {
    if (el.dataset.parcalandi) return;
    el.dataset.parcalandi = '1';
    el.setAttribute('aria-label', el.textContent.trim());
    var asil = el.innerHTML;   // animasyon bitince geri konacak (aşağıda)
    var sira = 0;
    (function gez(dugum) {
        Array.prototype.slice.call(dugum.childNodes).forEach(function (n) {
            if (n.nodeType === 3) {
                var parca = document.createDocumentFragment();
                // harf harf bölerken birleşik işaretler ("İ" = I ve üst nokta gibi) harften ayrılmasın
                var birimler = harfHarf ? (n.textContent.match(/\s+|\P{M}\p{M}*/gu) || []) : n.textContent.split(/(\s+)/);
                birimler.forEach(function (b) {
                    if (b === '' ) return;
                    if (/^\s+$/.test(b)) { parca.appendChild(document.createTextNode(b)); return; }
                    var s = document.createElement('span');
                    s.className = 'parca'; s.textContent = b; s.setAttribute('aria-hidden', 'true');
                    s.style.setProperty('--i', sira++);
                    parca.appendChild(s);
                });
                n.replaceWith(parca);
            } else if (n.nodeType === 1) gez(n);
        });
    })(el);
    if (!harfHarf) el.style.setProperty('--adim', '70ms');
    el.classList.add('bolundu');
    // Son parça netleşince başlık eski düz metnine döner. Harfler ayrı kutulardayken yazı tipinin
    // harf aralığı ayarı (kerning) çalışmıyor, "r," gibi yerlerde boşluk açılıyordu. Düz metinde aralık doğru.
    var parcalar = el.querySelectorAll('.parca');
    var son = parcalar[parcalar.length - 1];
    if (son) son.addEventListener('animationend', function () {
        el.innerHTML = asil; el.classList.remove('bolundu'); el.removeAttribute('aria-label');
    }, { once: true });
}
if (!hareketIstemiyor) {
    document.querySelectorAll('.ozet-selam .satir > span').forEach(function (el) { parcala(el, true); });
    document.querySelectorAll('.sayfa-basi h1, .hesap-kutusu h1, .durum-sayfasi h1').forEach(function (el) { parcala(el, false); });
}

// ------------------------------------------------------------------
// Sayaç rakamları: "12.400 TL", "34 dk", "7" gibi metinlerde her rakam 0-9 arası bir sütuna dönüşür
// ve kendi rakamına kayar (eski kilometre sayacı gibi). Rakam olmayan karakterler aynen kalır.
// Sayfanın kendi betiği (geri sayım gibi) metni sonra değiştirirse normal metne döner, sorun olmaz.
// DOMContentLoaded kullanılıyor, sayfa betikleri ilk değeri yazdıktan sonra çalışsın diye.
// ------------------------------------------------------------------
document.addEventListener('DOMContentLoaded', function () {
    if (hareketIstemiyor) return;
    document.querySelectorAll('.sayi-deger, .buyuk-sayi, .geri-sayim-sayi, .cubuk-sayi, [data-sayac]').forEach(function (el, sira) {
        var metin = el.textContent.trim();
        if (!/\d/.test(metin) || el.children.length) return;
        el.setAttribute('aria-label', metin);
        el.textContent = '';
        el.classList.add('sayac-hazir');
        var sonSutun = null;
        Array.from(metin).forEach(function (ch, i) {
            if (!/\d/.test(ch)) { var d = document.createElement('span'); d.setAttribute('aria-hidden', 'true'); d.textContent = ch === ' ' ? ' ' : ch; el.appendChild(d); return; }
            var kutu = document.createElement('span'); kutu.className = 'sayac-rakam'; kutu.setAttribute('aria-hidden', 'true');
            var sutun = document.createElement('span');
            for (var t = 0; t < 2; t++) for (var r = 0; r < 10; r++) { var s = document.createElement('span'); s.textContent = r; sutun.appendChild(s); }
            sutun.style.transitionDelay = (0.25 + sira * 0.08 + i * 0.06) + 's';
            // Kutu hedef rakamın kendi genişliğinde olsun ("1" dar, "8" geniş). Yoksa her rakam
            // en geniş rakam kadar yer kaplar ve "1 8" gibi aralıklı görünür.
            var olcu = document.createElement('span'); olcu.textContent = ch; el.appendChild(olcu);
            kutu.style.width = olcu.getBoundingClientRect().width + 'px'; el.removeChild(olcu);
            kutu.appendChild(sutun); el.appendChild(kutu); sonSutun = sutun;
            // iki kare bekle: tarayıcı önce 0 konumunu çizsin, sonra hedefe kaysın
            requestAnimationFrame(function () { requestAnimationFrame(function () { sutun.style.transform = 'translateY(-' + ((10 + +ch) * 1.15) + 'em)'; }); });
        });
        // Son rakam yerine oturunca sayaç parçaları kaldırılır ve düz metin geri gelir
        // (kopyala-yapıştır ve ekran okuyucu için daha temiz).
        if (sonSutun) sonSutun.addEventListener('transitionend', function () {
            if (!el.classList.contains('sayac-hazir')) return;
            el.textContent = metin; el.classList.remove('sayac-hazir'); el.removeAttribute('aria-label');
        }, { once: true });
    });
});

// ------------------------------------------------------------------
// Fareye bağlı efektler (sadece fare varsa ve animasyon kapalı değilse)
//   - .isik: kartın kenarındaki ışık imleci takip eder (--mx, --my)
//   - .egik: hayvan kartı imlece göre 3D eğilir, üstünde parlama gezer
//   - .miknatis: ana düğme imlece doğru hafifçe çekilir
// requestAnimationFrame ile her karede en fazla bir güncelleme yapılır.
// ------------------------------------------------------------------
(function () {
    if (!fareVar || hareketIstemiyor) return;

    function izle(el, fn) {
        var bekleyen = null;
        el.addEventListener('pointermove', function (e) {
            if (bekleyen) return;
            bekleyen = requestAnimationFrame(function () { fn(e, el.getBoundingClientRect()); bekleyen = null; });
        });
    }

    document.querySelectorAll('.ozet-kart, .panel, .adim-kutusu, .randevu-ozeti, .isikli').forEach(function (k) {
        k.classList.add('isik');
        izle(k, function (e, r) {
            k.style.setProperty('--mx', (e.clientX - r.left) + 'px');
            k.style.setProperty('--my', (e.clientY - r.top) + 'px');
        });
    });

    document.querySelectorAll('.hayvan-kart').forEach(function (k) {
        k.classList.add('egik');
        var p = document.createElement('span'); p.className = 'parlama'; p.setAttribute('aria-hidden', 'true'); k.appendChild(p);
        izle(k, function (e, r) {
            var x = (e.clientX - r.left) / r.width, y = (e.clientY - r.top) / r.height;
            k.style.transform = 'rotateY(' + ((x - .5) * 10) + 'deg) rotateX(' + ((.5 - y) * 10) + 'deg) translateZ(4px)';
            k.style.setProperty('--px', (x * 100) + '%');
            k.style.setProperty('--py', (y * 100) + '%');
        });
        k.addEventListener('pointerleave', function () { k.style.transform = ''; });
    });

    document.querySelectorAll('.miknatis, .sayfa-basi .btn-primary, .ozet-kart .btn-primary').forEach(function (b) {
        izle(b, function (e, r) {
            b.style.transform = 'translate(' + ((e.clientX - r.left - r.width / 2) * .18) + 'px,' + ((e.clientY - r.top - r.height / 2) * .3) + 'px)';
        });
        b.addEventListener('pointerleave', function () { b.style.transform = ''; });
    });
})();

// ------------------------------------------------------------------
// Form gönderilirken düğmede dönen bir işaret gösterilir (çift tıklamayı da engeller).
// Tarayıcı doğrulaması (jquery.validate) varsa ve form geçersizse düğmeye dokunulmaz,
// hatalı alanlar CSS'teki "salla" animasyonuyla belli olur.
// ------------------------------------------------------------------
document.addEventListener('submit', function (e) {
    var form = e.target;
    if (e.defaultPrevented || form.method.toLowerCase() !== 'post') return;
    if (window.jQuery && jQuery(form).data('validator') && !jQuery(form).valid()) return;
    var dugme = e.submitter || form.querySelector('button[type=submit]');
    if (!dugme || !dugme.classList.contains('btn')) return;
    // onsubmit="return confirm(...)" iptal edilirse buraya gelmeden defaultPrevented olur
    setTimeout(function () { if (!e.defaultPrevented) dugme.classList.add('gonderiliyor'); }, 0);
});
// Geri tuşuyla dönülen sayfada (bfcache) düğme dönmeye devam etmesin
window.addEventListener('pageshow', function () {
    document.querySelectorAll('.gonderiliyor').forEach(function (b) { b.classList.remove('gonderiliyor'); });
});
