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
// Relleno del área bajo una curva: el color de la línea, que se desvanece hacia abajo.
function degradado(chart, color) {
    const area = chart.chartArea;
    if (!area) return 'transparent';   // la primera vez, el gráfico todavía no tiene medidas
    const g = chart.ctx.createLinearGradient(0, area.top, 0, area.bottom);
    g.addColorStop(0, conAlfa(color, .28));
    g.addColorStop(1, conAlfa(color, 0));
    return g;
}

// "#C5CAD6" -> "rgba(197, 202, 214, a)". Si el color no es hexadecimal, se usa tal cual.
function conAlfa(color, alfa) {
    const m = /^#([0-9a-f]{6})$/i.exec((color || '').trim());
    if (!m) return color;
    const n = parseInt(m[1], 16);
    return `rgba(${n >> 16}, ${(n >> 8) & 255}, ${n & 255}, ${alfa})`;
}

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
    // Seguimiento de gastos: dos curvas. "Gastado" es una línea suave con el área sombreada;
    // "Previsto", una curva punteada. Un mes excedido se marca en rojo (el punto y el tramo
    // que llega a él). 'monotone' evita que la curva se pase por arriba o abajo de los datos.
    crearSeguimiento: function (canvasId, labels, presupuestadoData, gastadoData) {
        const normal = tema('--ui-barra'), excedido = tema('--ui-peligro');
        const esExcedido = i => gastadoData[i] > presupuestadoData[i] && presupuestadoData[i] > 0;
        const colores = gastadoData.map((g, i) => esExcedido(i) ? excedido : normal);

        return this._dibujar(canvasId, 'crearSeguimiento', arguments, ctx => new Chart(ctx, {
            type: 'line',
            data: {
                labels: labels,
                datasets: [
                    {
                        label: 'Previsto',
                        data: presupuestadoData,
                        borderColor: tema('--ui-acento'),
                        borderWidth: 2,
                        borderDash: [6, 4],
                        cubicInterpolationMode: 'monotone',
                        pointRadius: 0,
                        pointHoverRadius: 4,
                        fill: false,
                        order: 0
                    },
                    {
                        label: 'Gastado',
                        data: gastadoData,
                        borderColor: normal,
                        borderWidth: 2.5,
                        cubicInterpolationMode: 'monotone',
                        segment: { borderColor: c => esExcedido(c.p1DataIndex) ? excedido : normal },
                        fill: 'origin',
                        backgroundColor: c => degradado(c.chart, normal),
                        pointRadius: 4,
                        pointHoverRadius: 6,
                        pointBackgroundColor: colores,
                        pointBorderColor: tema('--ui-superficie'),
                        pointBorderWidth: 2,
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
