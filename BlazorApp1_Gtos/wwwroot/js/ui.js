// Comportamiento del layout (que es estático, sin Blazor interactivo): tema claro u oscuro y menú del celular.
window.sagfUi = {
    // Cambia entre tema oscuro y claro. La elección queda en una cookie que lee App.razor al armar la página.
    alternarTema: function () {
        const html = document.documentElement;
        const nuevo = html.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
        html.setAttribute('data-bs-theme', nuevo);
        document.cookie = 'sagf-tema=' + nuevo + '; path=/; max-age=31536000; samesite=lax';
        // Los gráficos toman los colores del tema al dibujarse: se vuelven a dibujar.
        if (window.sagfCharts && window.sagfCharts.redibujar) {
            window.sagfCharts.redibujar();
        }
    },

    // Abre o cierra el menú completo en el celular (botón "Más" de la barra inferior).
    menu: function (abrir) {
        const abierto = typeof abrir === 'boolean' ? abrir : !document.body.classList.contains('ui-menu-abierto');
        document.body.classList.toggle('ui-menu-abierto', abierto);
        document.querySelectorAll('[data-ui-menu]').forEach(function (b) {
            b.setAttribute('aria-expanded', abierto ? 'true' : 'false');
        });
    }
};

// Elegir una pantalla del menú lo cierra; Escape también.
document.addEventListener('click', function (e) {
    if (e.target.closest('#ui-menu a')) {
        sagfUi.menu(false);
    }
});

document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape' && document.body.classList.contains('ui-menu-abierto')) {
        sagfUi.menu(false);
    }
});
