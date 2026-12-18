// Dashboard grafikleri (Chart.js). Veriler <canvas data-grafik="..."> niteliğinden okunur.
(function () {
    'use strict';
    if (!window.Chart) return;

    var grafikler = [];
    var paraBicimi = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY', maximumFractionDigits: 0 });
    var kisaPara = new Intl.NumberFormat('tr-TR', { notation: 'compact', maximumFractionDigits: 1 });

    function renkler() {
        var stil = getComputedStyle(document.documentElement);
        var oku = function (ad) { return stil.getPropertyValue(ad).trim(); };
        return {
            marka: oku('--marka'),
            metin: oku('--metin-soluk'),
            cizgi: oku('--cizgi'),
            yuzey: oku('--yuzey')
        };
    }

    function veri(id) {
        var tuval = document.getElementById(id);
        if (!tuval) return null;
        try { return { tuval: tuval, veri: JSON.parse(tuval.dataset.grafik) }; } catch (e) { return null; }
    }

    function olustur() {
        grafikler.forEach(function (g) { g.destroy(); });
        grafikler = [];

        var r = renkler();
        Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
        Chart.defaults.color = r.metin;

        var kategori = veri('kategoriGrafigi');
        if (kategori) {
            var baglam = kategori.tuval.getContext('2d');
            var gradyan = baglam.createLinearGradient(0, 0, 0, kategori.tuval.clientHeight || 280);
            gradyan.addColorStop(0, r.marka);
            gradyan.addColorStop(1, 'rgba(139, 92, 246, 0.55)');

            grafikler.push(new Chart(kategori.tuval, {
                type: 'bar',
                data: {
                    labels: kategori.veri.map(function (k) { return k.ad; }),
                    datasets: [{
                        label: 'Stok değeri',
                        data: kategori.veri.map(function (k) { return k.stokDegeri; }),
                        backgroundColor: gradyan,
                        borderRadius: 8,
                        borderSkipped: false,
                        maxBarThickness: 56
                    }]
                },
                options: {
                    maintainAspectRatio: false,
                    plugins: {
                        legend: { display: false },
                        tooltip: {
                            padding: 10,
                            cornerRadius: 8,
                            callbacks: {
                                label: function (c) { return ' ' + paraBicimi.format(c.parsed.y); },
                                afterLabel: function (c) { return ' ' + kategori.veri[c.dataIndex].urunSayisi + ' ürün'; }
                            }
                        }
                    },
                    scales: {
                        x: { grid: { display: false }, border: { display: false } },
                        y: {
                            beginAtZero: true,
                            border: { display: false },
                            grid: { color: r.cizgi },
                            ticks: { callback: function (v) { return kisaPara.format(v) + ' ₺'; } }
                        }
                    }
                }
            }));
        }

        var stok = veri('stokGrafigi');
        if (stok) {
            grafikler.push(new Chart(stok.tuval, {
                type: 'doughnut',
                data: {
                    labels: ['Yeterli', 'Kritik', 'Tükendi'],
                    datasets: [{
                        data: [stok.veri.yeterli, stok.veri.kritik, stok.veri.tukendi],
                        backgroundColor: ['#10b981', '#f59e0b', '#ef4444'],
                        borderColor: r.yuzey,
                        borderWidth: 3,
                        hoverOffset: 6
                    }]
                },
                options: {
                    maintainAspectRatio: false,
                    cutout: '72%',
                    plugins: { legend: { display: false }, tooltip: { padding: 10, cornerRadius: 8 } }
                }
            }));
        }
    }

    document.addEventListener('DOMContentLoaded', olustur);
    document.addEventListener('tema-degisti', olustur);
})();
