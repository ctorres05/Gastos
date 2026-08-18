using BlazorApp1_Gtos.Data;
using BlazorApp1_Gtos.Models;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1_Gtos.Services;

public class PresupuestoService
{
    private readonly ApplicationDbContext _db;

    public PresupuestoService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PresupuestoMensual?> GetByPeriodoAsync(int anio, int mes) =>
        await _db.PresupuestosMensuales
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Concepto)
            .FirstOrDefaultAsync(p => p.Anio == anio && p.Mes == mes);

    public async Task<List<PresupuestoMensual>> GetAllAsync() =>
        await _db.PresupuestosMensuales
            .OrderByDescending(p => p.Anio)
            .ThenByDescending(p => p.Mes)
            .ToListAsync();

    public async Task<bool> ExistePeriodoAsync(int anio, int mes) =>
        await _db.PresupuestosMensuales.AnyAsync(p => p.Anio == anio && p.Mes == mes);

    public async Task<PresupuestoMensual> CrearAsync(int anio, int mes, string? observacion,
        List<PresupuestoMensualDetalle> detalles)
    {
        var presupuesto = new PresupuestoMensual
        {
            Anio = anio,
            Mes = mes,
            Observacion = observacion,
            FechaCreacion = DateTime.UtcNow,
            Detalles = detalles
        };
        _db.PresupuestosMensuales.Add(presupuesto);
        await _db.SaveChangesAsync();
        return presupuesto;
    }

    public async Task ActualizarDetallesAsync(int presupuestoId, List<PresupuestoMensualDetalle> detallesNuevos)
    {
        var presupuesto = await _db.PresupuestosMensuales
            .Include(p => p.Detalles)
            .FirstOrDefaultAsync(p => p.Id == presupuestoId);

        if (presupuesto is null) return;

        // Eliminar detalles que ya no estan
        var idsNuevos = detallesNuevos.Where(d => d.Id > 0).Select(d => d.Id).ToList();
        var aEliminar = presupuesto.Detalles.Where(d => !idsNuevos.Contains(d.Id)).ToList();
        _db.PresupuestosMensualesDetalle.RemoveRange(aEliminar);

        // Actualizar existentes y agregar nuevos
        foreach (var detalle in detallesNuevos)
        {
            if (detalle.Id > 0)
            {
                var existente = presupuesto.Detalles.First(d => d.Id == detalle.Id);
                existente.ImportePresupuestado = detalle.ImportePresupuestado;
            }
            else
            {
                detalle.PresupuestoMensualId = presupuestoId;
                _db.PresupuestosMensualesDetalle.Add(detalle);
            }
        }

        await _db.SaveChangesAsync();
    }

    public async Task ActualizarObservacionAsync(int presupuestoId, string? observacion)
    {
        var presupuesto = await _db.PresupuestosMensuales.FindAsync(presupuestoId);
        if (presupuesto is null) return;
        presupuesto.Observacion = observacion;
        await _db.SaveChangesAsync();
    }

    public async Task<PresupuestoMensual?> GetMesAnteriorAsync(int anio, int mes)
    {
        var (anioAnt, mesAnt) = mes == 1 ? (anio - 1, 12) : (anio, mes - 1);
        return await GetByPeriodoAsync(anioAnt, mesAnt);
    }

    public async Task<PresupuestoMensual?> GetByIdAsync(int id) =>
        await _db.PresupuestosMensuales
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Concepto)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<List<ResumenConceptoDto>> GetResumenMensualAsync(int anio, int mes)    {
        var presupuesto = await _db.PresupuestosMensuales
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Concepto)
            .FirstOrDefaultAsync(p => p.Anio == anio && p.Mes == mes);

        if (presupuesto is null) return [];

        var gastosPorConcepto = await _db.Gastos
            .Where(g => g.PresupuestoMensualId == presupuesto.Id)
            .GroupBy(g => g.ConceptoId)
            .Select(g => new { ConceptoId = g.Key, Total = g.Sum(x => x.Importe) })
            .ToListAsync();

        return presupuesto.Detalles
            .OrderBy(d => d.Concepto.Tipo)
            .ThenBy(d => d.Concepto.Nombre)
            .Select(d =>
            {
                var gastado = gastosPorConcepto.FirstOrDefault(g => g.ConceptoId == d.ConceptoId)?.Total ?? 0;
                return new ResumenConceptoDto
                {
                    ConceptoNombre = d.Concepto.Nombre,
                    Tipo = d.Concepto.Tipo,
                    Presupuestado = d.ImportePresupuestado,
                    Gastado = gastado,
                    Diferencia = d.ImportePresupuestado - gastado,
                    PorcentajeEjecucion = d.ImportePresupuestado == 0 ? 0
                        : Math.Round(gastado / d.ImportePresupuestado * 100, 1)
                };
            })
            .ToList();
    }

    public async Task<List<ComparativoMesDto>> GetComparativoAnualAsync(int anio)
    {
        var presupuestos = await _db.PresupuestosMensuales
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Concepto)
            .Where(p => p.Anio == anio)
            .ToListAsync();

        var presupuestoIds = presupuestos.Select(p => p.Id).ToList();

        var gastos = await _db.Gastos
            .Include(g => g.Concepto)
            .Where(g => presupuestoIds.Contains(g.PresupuestoMensualId))
            .ToListAsync();

        var cultura = new System.Globalization.CultureInfo("es-AR");
        var resultado = new List<ComparativoMesDto>();

        for (int mes = 1; mes <= 12; mes++)
        {
            var presupuesto = presupuestos.FirstOrDefault(p => p.Mes == mes);
            var gastosMes = gastos.Where(g => g.PresupuestoMensual?.Mes == mes ||
                presupuesto != null && g.PresupuestoMensualId == presupuesto.Id).ToList();

            resultado.Add(new ComparativoMesDto
            {
                Mes = mes,
                NombreMes = new DateTime(2000, mes, 1).ToString("MMM", cultura).ToUpperInvariant(),
                TieneDatos = presupuesto is not null,
                IngresosPresupuestados = presupuesto?.Detalles
                    .Where(d => d.Concepto.Tipo == TipoConcepto.Ingreso)
                    .Sum(d => d.ImportePresupuestado) ?? 0,
                EgresosPresupuestados = presupuesto?.Detalles
                    .Where(d => d.Concepto.Tipo == TipoConcepto.Egreso)
                    .Sum(d => d.ImportePresupuestado) ?? 0,
                IngresosReales = gastosMes
                    .Where(g => g.Concepto.Tipo == TipoConcepto.Ingreso)
                    .Sum(g => g.Importe),
                EgresosReales = gastosMes
                    .Where(g => g.Concepto.Tipo == TipoConcepto.Egreso)
                    .Sum(g => g.Importe)
            });
        }

        return resultado;
    }

    public async Task<List<ResumenRubroDto>> GetResumenPorRubroAsync(int anio, int mes)
    {
        var presupuesto = await _db.PresupuestosMensuales
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Concepto)
                    .ThenInclude(c => c.Rubros)
                        .ThenInclude(cr => cr.Rubro)
            .FirstOrDefaultAsync(p => p.Anio == anio && p.Mes == mes);

        if (presupuesto is null) return [];

        var gastosPorConcepto = await _db.Gastos
            .Where(g => g.PresupuestoMensualId == presupuesto.Id)
            .GroupBy(g => g.ConceptoId)
            .Select(g => new { ConceptoId = g.Key, Total = g.Sum(x => x.Importe) })
            .ToListAsync();

        var resultado = new Dictionary<string, ResumenRubroDto>(StringComparer.OrdinalIgnoreCase);

        foreach (var detalle in presupuesto.Detalles)
        {
            var rubroItems = detalle.Concepto.Rubros
                .Where(cr => cr.Rubro.Activo)
                .Select(cr => (Id: (int?)cr.Rubro.Id, cr.Rubro.Nombre))
                .ToList();

            if (!rubroItems.Any())
                rubroItems.Add((Id: null, Nombre: "SIN RUBRO"));

            var gastado = gastosPorConcepto.FirstOrDefault(g => g.ConceptoId == detalle.ConceptoId)?.Total ?? 0;

            foreach (var rubro in rubroItems)
            {
                if (!resultado.TryGetValue(rubro.Nombre, out var fila))
                {
                    fila = new ResumenRubroDto { RubroId = rubro.Id, RubroNombre = rubro.Nombre };
                    resultado[rubro.Nombre] = fila;
                }

                if (detalle.Concepto.Tipo == TipoConcepto.Ingreso)
                {
                    fila.IngresosPresupuestados += detalle.ImportePresupuestado;
                    fila.IngresosReales += gastado;
                }
                else
                {
                    fila.EgresosPresupuestados += detalle.ImportePresupuestado;
                    fila.EgresosReales += gastado;
                }
            }
        }

        return resultado.Values
            .OrderBy(r => r.RubroNombre)
            .ToList();
    }
}
