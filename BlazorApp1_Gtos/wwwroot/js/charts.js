// Estilo común de todos los gráficos: misma tipografía y colores neutros que la app.
// Los lienzos viven en contenedores con alto fijo (.ui-grafico), por eso no se mantiene la proporción.
if (window.Chart) {
    Chart.defaults.font.family = "'Public Sans', system-ui, sans-serif";
    Chart.defaults.color = '#64748b';
    Chart.defaults.borderColor = '#e2e8f0';
    Chart.defaults.maintainAspectRatio = false;
    Chart.defaults.plugins.legend.labels.boxWidth = 12;
    Chart.defaults.plugins.legend.labels.boxHeight = 12;
    Chart.defaults.plugins.tooltip.backgroundColor = '#1e293b';
    Chart.defaults.plugins.tooltip.padding = 10;
    Chart.defaults.plugins.tooltip.cornerRadius = 6;
    Chart.defaults.elements.bar.borderRadius = 4;
}

window.sagfCharts = {
    instancias: {},

    crearGraficoUsuarios: function (canvasId, labels, ingresosData, egresosData) {
        if (this.instancias[canvasId]) {
            this.instancias[canvasId].destroy();
        }

        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        this.instancias[canvasId] = new Chart(ctx, {
            type: 'bar',
            data: {
                labels: labels,
                datasets: [
                    {
                        label: 'Ingresos',
                        data: ingresosData,
                        backgroundColor: '#15803d',
                        borderColor: '#15803d',
                        borderWidth: 1
                    },
                    {
                        label: 'Egresos',
                        data: egresosData,
                        backgroundColor: '#1e40af',
                        borderColor: '#1e40af',
                        borderWidth: 1
                    }
                ]
            },
            options: {
                responsive: true,
                plugins: {
                    legend: { position: 'top' },
                    tooltip: {
                        callbacks: {
                            label: function (context) {
                                return context.dataset.label + ': $' +
                                    context.parsed.y.toLocaleString('es-AR', { minimumFractionDigits: 2 });
                            }
                        }
                    }
                },
                scales: {
                    y: {
                        beginAtZero: true,
                        ticks: {
                            callback: function (value) {
                                return '$' + value.toLocaleString('es-AR');
                            }
                        }
                    }
                }
            }
        });
    },

    crearDona: function (canvasId, labels, data, colors) {
        if (this.instancias[canvasId]) {
            this.instancias[canvasId].destroy();
        }

        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        this.instancias[canvasId] = new Chart(ctx, {
            type: 'doughnut',
            data: {
                labels: labels,
                datasets: [{
                    data: data,
                    backgroundColor: colors,
                    borderColor: '#fff',
                    borderWidth: 2
                }]
            },
            options: {
                responsive: true,
                cutout: '60%',
                plugins: {
                    legend: { position: 'right' },
                    tooltip: {
                        callbacks: {
                            label: function (context) {
                                const total = context.dataset.data.reduce((a, b) => a + b, 0);
                                const pct = total > 0 ? ((context.parsed / total) * 100).toFixed(1) : 0;
                                return context.label + ': $' +
                                    context.parsed.toLocaleString('es-AR', { minimumFractionDigits: 2 }) +
                                    ' (' + pct + '%)';
                            }
                        }
                    }
                }
            }
        });
    },

    crearEvolucion: function (canvasId, labels, objetivoData, actualData) {
        if (this.instancias[canvasId]) {
            this.instancias[canvasId].destroy();
        }

        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        this.instancias[canvasId] = new Chart(ctx, {
            type: 'line',
            data: {
                labels: labels,
                datasets: [
                    {
                        label: 'Objetivo',
                        data: objetivoData,
                        borderColor: '#1e40af',
                        backgroundColor: 'rgba(30, 64, 175, 0.08)',
                        borderWidth: 2,
                        pointRadius: 4,
                        pointBackgroundColor: '#1e40af',
                        tension: 0.3,
                        fill: false
                    },
                    {
                        label: 'Actual',
                        data: actualData,
                        borderColor: '#15803d',
                        backgroundColor: 'rgba(21, 128, 61, 0.08)',
                        borderWidth: 2,
                        pointRadius: 4,
                        pointBackgroundColor: '#15803d',
                        tension: 0.3,
                        fill: true
                    }
                ]
            },
            options: {
                responsive: true,
                plugins: {
                    legend: { position: 'top' },
                    tooltip: {
                        callbacks: {
                            label: function (context) {
                                return context.dataset.label + ': $' +
                                    context.parsed.y.toLocaleString('es-AR', { minimumFractionDigits: 2 });
                            }
                        }
                    }
                },
                scales: {
                    y: {
                        beginAtZero: true,
                        ticks: {
                            callback: function (value) {
                                return '$' + value.toLocaleString('es-AR');
                            }
                        }
                    }
                }
            }
        });
    },

    crearIngresosVsPagado: function (canvasId, labels, pagadoData, ingresosData) {
        if (this.instancias[canvasId]) {
            this.instancias[canvasId].destroy();
        }

        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        this.instancias[canvasId] = new Chart(ctx, {
            type: 'bar',
            data: {
                labels: labels,
                datasets: [
                    {
                        label: 'Pagado',
                        data: pagadoData,
                        backgroundColor: '#1e40af',
                        borderColor: '#1e40af',
                        borderWidth: 1
                    },
                    {
                        label: 'Ingresos',
                        data: ingresosData,
                        backgroundColor: '#15803d',
                        borderColor: '#15803d',
                        borderWidth: 1
                    }
                ]
            },
            options: {
                responsive: true,
                plugins: {
                    legend: { position: 'top' },
                    tooltip: {
                        callbacks: {
                            label: function (context) {
                                return context.dataset.label + ': $' +
                                    context.parsed.y.toLocaleString('es-AR', { minimumFractionDigits: 2 });
                            }
                        }
                    }
                },
                scales: {
                    y: {
                        beginAtZero: true,
                        ticks: {
                            callback: function (value) {
                                return '$' + value.toLocaleString('es-AR');
                            }
                        }
                    }
                }
            }
        });
    },

    // Seguimiento: barras = gastado (rojas si superan el presupuesto), línea escalonada = presupuestado.
    crearSeguimiento: function (canvasId, labels, presupuestadoData, gastadoData) {
        if (this.instancias[canvasId]) {
            this.instancias[canvasId].destroy();
        }

        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        const azul = '#1e40af', rojo = '#be123c', gris = '#94a3b8';
        const colores = gastadoData.map((g, i) => g > presupuestadoData[i] && presupuestadoData[i] > 0 ? rojo : azul);
        const pesos = v => '$ ' + v.toLocaleString('es-AR', { maximumFractionDigits: 0 });

        this.instancias[canvasId] = new Chart(ctx, {
            data: {
                labels: labels,
                datasets: [
                    {
                        type: 'line',
                        label: 'Presupuestado',
                        data: presupuestadoData,
                        borderColor: gris,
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
                        borderRadius: 4,
                        maxBarThickness: 48,
                        order: 1
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: {
                        position: 'bottom',
                        align: 'start',
                        labels: { boxWidth: 12, boxHeight: 12, color: '#475569' }
                    },
                    tooltip: {
                        callbacks: {
                            label: c => c.dataset.label + ': ' + pesos(c.parsed.y)
                        }
                    }
                },
                scales: {
                    x: { grid: { display: false }, ticks: { color: '#475569' } },
                    y: {
                        beginAtZero: true,
                        border: { display: false },
                        grid: { color: '#e2e8f0' },
                        ticks: { color: '#64748b', callback: v => pesos(v) }
                    }
                }
            }
        });
    },

    destruir: function (canvasId) {
        if (this.instancias[canvasId]) {
            this.instancias[canvasId].destroy();
            delete this.instancias[canvasId];
        }
    }
};
