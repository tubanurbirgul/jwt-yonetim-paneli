// <head> içinde, sayfa çizilmeden önce çalışır: koyu temada beyaz "flaş" olmaz.
(function () {
    var kayitli = null;
    try { kayitli = localStorage.getItem('tema'); } catch (e) { /* gizli mod vb. */ }
    var tema = kayitli || (window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
    document.documentElement.setAttribute('data-bs-theme', tema);
})();
