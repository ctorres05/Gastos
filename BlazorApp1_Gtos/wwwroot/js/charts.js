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
                        backgroundColor: 'rgba(25, 135, 84, 0.7)',
                        borderColor: 'rgba(25, 135, 84, 1)',
                        borderWidth: 1
                    },
                    {
                        label: 'Egresos',
                        data: egresosData,
                        backgroundColor: 'rgba(220, 53, 69, 0.7)',
                        borderColor: 'rgba(220, 53, 69, 1)',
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
                        borderColor: '#0d6efd',
                        backgroundColor: 'rgba(13, 110, 253, 0.1)',
                        borderWidth: 2,
                        pointRadius: 4,
                        pointBackgroundColor: '#0d6efd',
                        tension: 0.3,
                        fill: false
                    },
                    {
                        label: 'Actual',
                        data: actualData,
                        borderColor: '#198754',
                        backgroundColor: 'rgba(25, 135, 84, 0.1)',
                        borderWidth: 2,
                        pointRadius: 4,
                        pointBackgroundColor: '#198754',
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
                        backgroundColor: 'rgba(13, 110, 253, 0.7)',
                        borderColor: 'rgba(13, 110, 253, 1)',
                        borderWidth: 1
                    },
                    {
                        label: 'Ingresos',
                        data: ingresosData,
                        backgroundColor: 'rgba(25, 135, 84, 0.7)',
                        borderColor: 'rgba(25, 135, 84, 1)',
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

    crearSeguimiento: function (canvasId, labels, presupuestadoData, gastadoData) {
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
                        label: 'Presupuestado',
                        data: presupuestadoData,
                        borderColor: '#198754',
                        backgroundColor: 'rgba(25, 135, 84, 0.1)',
                        borderWidth: 2,
                        pointRadius: 4,
                        pointBackgroundColor: '#198754',
                        tension: 0.3,
                        fill: false
                    },
                    {
                        label: 'Gastado',
                        data: gastadoData,
                        borderColor: '#0d6efd',
                        backgroundColor: 'rgba(13, 110, 253, 0.1)',
                        borderWidth: 2,
                        pointRadius: 4,
                        pointBackgroundColor: '#0d6efd',
                        tension: 0.3,
                        fill: false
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

    destruir: function (canvasId) {
        if (this.instancias[canvasId]) {
            this.instancias[canvasId].destroy();
            delete this.instancias[canvasId];
        }
    }
};
