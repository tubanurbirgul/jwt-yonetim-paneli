// Genel arayüz davranışları.
// Content-Security-Policy satır içi script'e izin vermediği için tüm etkileşimler
// HTML'deki data-* nitelikleriyle buraya bağlanır.
(function () {
    'use strict';

    // Onay gerektiren formlar: <form data-onay="Emin misiniz?">
    document.addEventListener('submit', function (olay) {
        var form = olay.target;
        var mesaj = form instanceof HTMLFormElement ? form.dataset.onay : undefined;
        if (mesaj && !window.confirm(mesaj)) {
            olay.preventDefault();
        }
    });

    // Açık / koyu tema
    function temaUygula(tema) {
        document.documentElement.setAttribute('data-bs-theme', tema);
        try { localStorage.setItem('tema', tema); } catch (e) { /* önemsiz */ }
        document.dispatchEvent(new CustomEvent('tema-degisti', { detail: tema }));
    }

    document.addEventListener('click', function (olay) {
        var dugme = olay.target.closest('[data-tema-degistir]');
        if (!dugme) return;
        var simdiki = document.documentElement.getAttribute('data-bs-theme');
        temaUygula(simdiki === 'dark' ? 'light' : 'dark');
    });

    // Şifreyi göster / gizle
    document.addEventListener('click', function (olay) {
        var dugme = olay.target.closest('[data-sifre-goster]');
        if (!dugme) return;
        var alan = document.getElementById(dugme.dataset.sifreGoster);
        if (!alan) return;
        var gizli = alan.type === 'password';
        alan.type = gizli ? 'text' : 'password';
        dugme.setAttribute('aria-pressed', String(gizli));
        dugme.setAttribute('aria-label', gizli ? 'Şifreyi gizle' : 'Şifreyi göster');
        var ikon = dugme.querySelector('.bi');
        if (ikon) ikon.className = gizli ? 'bi bi-eye-slash' : 'bi bi-eye';
    });

    // Caps Lock uyarısı
    document.addEventListener('keyup', function (olay) {
        var alan = olay.target;
        if (!(alan instanceof HTMLInputElement) || !alan.dataset.capslock) return;
        var uyari = document.getElementById(alan.dataset.capslock);
        if (uyari && olay.getModifierState) {
            uyari.classList.toggle('gorunur', olay.getModifierState('CapsLock'));
        }
    });

    // Demo hesabıyla doldur
    document.addEventListener('click', function (olay) {
        var dugme = olay.target.closest('[data-demo-eposta]');
        if (!dugme) return;
        var form = dugme.closest('form') || document.querySelector('form');
        var eposta = document.getElementById('Email');
        var sifre = document.getElementById('Sifre');
        if (eposta && sifre) {
            eposta.value = dugme.dataset.demoEposta;
            sifre.value = dugme.dataset.demoSifre;
            sifre.focus();
        }
        if (dugme.dataset.demoGonder === 'true' && form) form.requestSubmit();
    });

    // Filtre formları: seçim değişince otomatik gönder
    document.addEventListener('change', function (olay) {
        var alan = olay.target;
        if (alan instanceof HTMLSelectElement && alan.form && alan.form.hasAttribute('data-otomatik-gonder')) {
            alan.form.requestSubmit();
        }
    });

    document.addEventListener('DOMContentLoaded', function () {
        // TempData bildirimlerini göster
        if (window.bootstrap) {
            document.querySelectorAll('.toast').forEach(function (t) {
                window.bootstrap.Toast.getOrCreateInstance(t, { delay: 5000 }).show();
            });
        }

        // "/" tuşu ile arama kutusuna odaklan
        var arama = document.querySelector('[data-kisayol-arama]');
        if (arama) {
            document.addEventListener('keydown', function (olay) {
                var hedef = olay.target;
                var yaziyor = hedef instanceof HTMLInputElement || hedef instanceof HTMLTextAreaElement || hedef instanceof HTMLSelectElement;
                if (olay.key === '/' && !yaziyor) {
                    olay.preventDefault();
                    arama.focus();
                }
            });
        }
    });
})();
