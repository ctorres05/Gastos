// Gráficos de la app (Chart.js). Los colores no están fijos: se leen de las variables --ui-* del tema
// (app.css) en el momento de dibujar. Al cambiar de tema, sagfUi llama a sagfCharts.redibujar().
// Los lienzos viven en contenedores con alto fijo (.ui-grafico), por eso no se mantiene la proporción.

// Valor actual de una variable CSS del tema, por ejemplo tema('--ui-ingreso').
function tema(variable) {
    return getComputedStyle(document.documentElement).getPropertyValue(variable).trim();
}

// Un color puede llegar como variable ('--ui-serie-1') o como color común.
function resolverColor(c) {
    return typeof c === 'string' && c.startsWith('--') ? tema(c) : c;
}

const pesos = v => '$ ' + Number(v).toLocaleString('es-AR', { maximumFractionDigits: 0 });

// Estilo común: misma letra que la app, ejes y grilla discretos, tooltip con los colores del tema.
function aplicarEstiloComun() {
    if (!window.Chart) return;
    const d = Chart.defaults;
    d.font.family = "'Hanken Grotesk', system-ui, sans-serif";
    d.color = tema('--ui-suave');
    d.borderColor = tema('--ui-linea');
    d.maintainAspectRatio = false;
    d.plugins.legend.labels.boxWidth = 12;
    d.plugins.legend.labels.boxHeight = 12;
    d.plugins.legend.labels.color = tema('--ui-tinta');
    d.plugins.tooltip.backgroundColor = tema('--ui-hundido');
    d.plugins.tooltip.titleColor = tema('--ui-tinta');
    d.plugins.tooltip.bodyColor = tema('--ui-tinta');
    d.plugins.tooltip.borderColor = tema('--ui-linea-fuerte');
    d.plugins.tooltip.borderWidth = 1;
    d.plugins.tooltip.padding = 10;
    d.plugins.tooltip.cornerRadius = 6;
    d.elements.bar.borderRadius = 4;
}

// Eje Y en pesos, sin borde, con grilla tenue.
function ejeYPesos() {
    return {
        beginAtZero: true,
        border: { display: false },
        grid: { color: tema('--ui-linea') },
        ticks: { callback: v => pesos(v) }
    };
}

window.sagfCharts = {
    instancias: {},
    // Última llamada de cada gráfico, para volver a dibujarlo con los colores nuevos al cambiar de tema.
    recetas: {},

    crearGraficoUsuarios: function (canvasId, labels, ingresosData, egresosData) {
        return this._dibujar(canvasId, 'crearGraficoUsuarios', arguments, ctx => new Chart(ctx, {
            type: 'bar',
            data: {
                labels: labels,
                datasets: [
                    { label: 'Ingresos', data: ingresosData, backgroundColor: tema('--ui-ingreso'), maxBarThickness: 48 },
                    { label: 'Egresos', data: egresosData, backgroundColor: tema('--ui-barra'), maxBarThickness: 48 }
                ]
            },
            options: {
                responsive: true,
                plugins: {
                    legend: { position: 'top', align: 'start' },
                    tooltip: { callbacks: { label: c => c.dataset.label + ': ' + pesos(c.parsed.y) } }
                },
                scales: { x: { grid: { display: false } }, y: ejeYPesos() }
            }
        }));
    },

    // colors: un color o variable por porción (por ejemplo '--ui-serie-1').
    crearDona: function (canvasId, labels, data, colors) {
        return this._dibujar(canvasId, 'crearDona', arguments, ctx => new Chart(ctx, {
            type: 'doughnut',
            data: {
                labels: labels,
                datasets: [{
                    data: data,
                    backgroundColor: colors.map(resolverColor),
                    // Separación de 2 px del color del panel entre porciones
                    borderColor: tema('--ui-superficie'),
                    borderWidth: 2
                }]
            },
            options: {
                responsive: true,
                cutout: '62%',
                plugins: {
                    legend: { position: 'right' },
                    tooltip: {
                        callbacks: {
                            label: function (c) {
                                const total = c.dataset.data.reduce((a, b) => a + b, 0);
                                const pct = total > 0 ? Math.round(c.parsed / total * 100) : 0;
                                return c.label + ': ' + pesos(c.parsed) + ' (' + pct + ' %)';
                            }
                        }
                    }
                }
            }
        }));
    },

    // Mi presupuesto personal: objetivo (línea punteada de referencia) contra lo acumulado.
    crearEvolucion: function (canvasId, labels, objetivoData, actualData) {
        return this._dibujar(canvasId, 'crearEvolucion', arguments, ctx => new Chart(ctx, {
            type: 'line',
            data: {
                labels: labels,
                datasets: [
                    {
                        label: 'Objetivo',
                        data: objetivoData,
                        borderColor: tema('--ui-suave'),
                        borderWidth: 2,
                        borderDash: [6, 4],
                        pointRadius: 0,
                        pointHoverRadius: 4,
                        tension: 0.3
                    },
                    {
                        label: 'Acumulado',
                        data: actualData,
                        borderColor: tema('--ui-acento'),
                        backgroundColor: tema('--ui-acento-suave'),
                        borderWidth: 2,
                        pointRadius: 4,
                        pointBackgroundColor: tema('--ui-acento'),
                        pointBorderColor: tema('--ui-superficie'),
                        pointBorderWidth: 2,
                        tension: 0.3,
                        fill: true
                    }
                ]
            },
            options: {
                responsive: true,
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: { position: 'top', align: 'start' },
                    tooltip: { callbacks: { label: c => c.dataset.label + ': ' + pesos(c.parsed.y) } }
                },
                scales: { x: { grid: { display: false } }, y: ejeYPesos() }
            }
        }));
    },

    crearIngresosVsPagado: function (canvasId, labels, pagadoData, ingresosData) {
        return this._dibujar(canvasId, 'crearIngresosVsPagado', arguments, ctx => new Chart(ctx, {
            type: 'bar',
            data: {
                labels: labels,
                datasets: [
                    { label: 'Pagado', data: pagadoData, backgroundColor: tema('--ui-barra'), maxBarThickness: 40 },
                    { label: 'Ingresos', data: ingresosData, backgroundColor: tema('--ui-ingreso'), maxBarThickness: 40 }
                ]
            },
            options: {
                responsive: true,
                plugins: {
                    legend: { position: 'top', align: 'start' },
                    tooltip: { callbacks: { label: c => c.dataset.label + ': ' + pesos(c.parsed.y) } }
                },
                scales: { x: { grid: { display: false } }, y: ejeYPesos() }
            }
        }));
    },

    // Seguimiento: barras = gastado (rojas si superan lo previsto), línea escalonada punteada = previsto.
    crearSeguimiento: function (canvasId, labels, presupuestadoData, gastadoData) {
        const normal = tema('--ui-barra'), excedido = tema('--ui-peligro');
        const colores = gastadoData.map((g, i) => g > presupuestadoData[i] && presupuestadoData[i] > 0 ? excedido : normal);

        return this._dibujar(canvasId, 'crearSeguimiento', arguments, ctx => new Chart(ctx, {
            data: {
                labels: labels,
                datasets: [
                    {
                        type: 'line',
                        label: 'Previsto',
                        data: presupuestadoData,
                        borderColor: tema('--ui-acento'),
                        borderWidth: 2,
                        borderDash: [6, 4],
                        pointRadius: 0,
                        pointHoverRadius: 4,
                        stepped: 'middle',
                        fill: false,
                        order: 0
                    },
                    {
                        type: 'bar',
                        label: 'Gastado',
                        data: gastadoData,
                        backgroundColor: colores,
                        maxBarThickness: 48,
                        order: 1
                    }
                ]
            },
            options: {
                responsive: true,
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: { position: 'bottom', align: 'start' },
                    tooltip: { callbacks: { label: c => c.dataset.label + ': ' + pesos(c.parsed.y) } }
                },
                scales: { x: { grid: { display: false } }, y: ejeYPesos() }
            }
        }));
    },

    destruir: function (canvasId) {
        if (this.instancias[canvasId]) {
            this.instancias[canvasId].destroy();
            delete this.instancias[canvasId];
        }
        delete this.recetas[canvasId];
    },

    // Vuelve a dibujar los gráficos que están en pantalla (se usa al cambiar de tema).
    redibujar: function () {
        for (const canvasId of Object.keys(this.recetas)) {
            const receta = this.recetas[canvasId];
            if (document.getElementById(canvasId)) {
                this[receta.funcion].apply(this, receta.args);
            } else {
                this.destruir(canvasId);
            }
        }
    },

    // Común a todos: reemplaza el gráfico anterior del lienzo y guarda la receta.
    _dibujar: function (canvasId, funcion, args, crear) {
        if (this.instancias[canvasId]) {
            this.instancias[canvasId].destroy();
        }
        const ctx = document.getElementById(canvasId);
        if (!ctx || !window.Chart) return;

        aplicarEstiloComun();
        this.recetas[canvasId] = { funcion: funcion, args: Array.from(args) };
        this.instancias[canvasId] = crear(ctx);
    }
};
