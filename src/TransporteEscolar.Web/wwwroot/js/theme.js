(function () {
    var STORAGE_KEY = 'te-theme';

    function obtenerTemaInicial() {
        try {
            var guardado = localStorage.getItem(STORAGE_KEY);
            if (guardado === 'dark' || guardado === 'light') return guardado;
        } catch (e) { }
        return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    }

    function aplicarTema(tema) {
        document.documentElement.setAttribute('data-theme', tema);
        document.documentElement.style.colorScheme = tema;
        var botones = document.querySelectorAll('[data-theme-toggle]');
        botones.forEach(function (btn) {
            var esOscuro = tema === 'dark';
            btn.setAttribute('aria-pressed', esOscuro ? 'true' : 'false');
            btn.setAttribute('aria-label', esOscuro ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro');
            btn.setAttribute('title', esOscuro ? 'Modo claro' : 'Modo oscuro');
            var sol = btn.querySelector('[data-ico-sol]');
            var luna = btn.querySelector('[data-ico-luna]');
            if (sol) sol.hidden = !esOscuro;
            if (luna) luna.hidden = esOscuro;
        });
    }

    // Aplicar de inmediato para evitar parpadeo (FOUC)
    var temaActual = obtenerTemaInicial();
    document.documentElement.setAttribute('data-theme', temaActual);
    document.documentElement.style.colorScheme = temaActual;

    document.addEventListener('DOMContentLoaded', function () {
        aplicarTema(document.documentElement.getAttribute('data-theme') || 'light');

        document.addEventListener('click', function (ev) {
            var btn = ev.target && ev.target.closest ? ev.target.closest('[data-theme-toggle]') : null;
            if (!btn) return;
            var actual = document.documentElement.getAttribute('data-theme') === 'dark' ? 'dark' : 'light';
            var siguiente = actual === 'dark' ? 'light' : 'dark';
            try { localStorage.setItem(STORAGE_KEY, siguiente); } catch (e) { }
            aplicarTema(siguiente);
        });
    });
})();
