using BlazorApp1_Gtos.Data;
using BlazorApp1_Gtos.Models;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1_Gtos.Services;

public class GastoService
{
    private readonly ApplicationDbContext _db;

    public GastoService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Gasto>> GetByPeriodoAsync(int anio, int mes) =>
        await CompletarNombresAsync(await _db.Gastos
            .Include(g => g.Concepto)
            .Include(g => g.PresupuestoMensual)
            .Where(g => g.PresupuestoMensual.Anio == anio && g.PresupuestoMensual.Mes == mes)
            .OrderByDescending(g => g.Fecha)
            .ThenBy(g => g.Concepto.Nombre)
            .ToListAsync());

    public async Task<Gasto?> GetByIdAsync(int id)
    {
        var gasto = await _db.Gastos
            .Include(g => g.Concepto)
            .Include(g => g.PresupuestoMensual) // GastoForm usa su año y mes al editar
            .FirstOrDefaultAsync(g => g.Id == id);
        if (gasto is not null)
            await CompletarNombresAsync([gasto]);
        return gasto;
    }

    // Completa Gasto.UsuarioNombre con el nombre de quien cargó cada movimiento.
    // Una sola consulta a la tabla de usuarios para toda la lista.
    private async Task<List<Gasto>> CompletarNombresAsync(List<Gasto> gastos)
    {
        var nombres = await NombresDeUsuariosAsync(gastos.Select(g => g.UsuarioId));
        foreach (var g in gastos)
            g.UsuarioNombre = nombres.GetValueOrDefault(g.UsuarioId, "");
        return gastos;
    }

    private async Task<Dictionary<string, string>> NombresDeUsuariosAsync(IEnumerable<string> ids)
    {
        var distintos = ids.Distinct().ToList();
        return await _db.Users
            .Where(u => distintos.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.NombreCompleto);
    }

    public async Task<decimal> GetTotalGastadoConceptoAsync(int presupuestoMensualId, int conceptoId) =>
        await _db.Gastos
            .Where(g => g.PresupuestoMensualId == presupuestoMensualId && g.ConceptoId == conceptoId)
            .SumAsync(g => g.Importe);

    public async Task<decimal> GetTotalGastadoConceptoSinGastoAsync(int presupuestoMensualId, int conceptoId, int excluirGastoId) =>
        await _db.Gastos
            .Where(g => g.PresupuestoMensualId == presupuestoMensualId && g.ConceptoId == conceptoId && g.Id != excluirGastoId)
            .SumAsync(g => g.Importe);

    public async Task<Gasto> CrearAsync(Gasto gasto)
    {
        gasto.FechaCarga = DateTime.UtcNow;
        _db.Gastos.Add(gasto);
        await _db.SaveChangesAsync();
        return gasto;
    }

    public async Task ActualizarAsync(Gasto gasto)
    {
        // La entidad llega del navegador (JSON): se copian solo los campos editables sobre la
        // que está en la base, así no se pisan relaciones ni datos que el cliente no debe cambiar.
        // El usuario que cargó el gasto no cambia al editarlo.
        var existente = await _db.Gastos.FindAsync(gasto.Id)
            ?? throw new InvalidOperationException("El gasto ya no existe.");
        existente.ConceptoId = gasto.ConceptoId;
        existente.PresupuestoMensualId = gasto.PresupuestoMensualId;
        existente.Fecha = gasto.Fecha;
        existente.Importe = gasto.Importe;
        existente.Descripcion = gasto.Descripcion;
        await _db.SaveChangesAsync();
    }

    public async Task EliminarAsync(int id)
    {
        var gasto = await _db.Gastos.FindAsync(id);
        if (gasto is not null)
        {
            _db.Gastos.Remove(gasto);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<List<Gasto>> GetByPeriodoYConceptoAsync(int anio, int mes, int conceptoId) =>
        await CompletarNombresAsync(await _db.Gastos
            .Include(g => g.Concepto)
            .Include(g => g.PresupuestoMensual)
            .Where(g => g.PresupuestoMensual.Anio == anio
                     && g.PresupuestoMensual.Mes == mes
                     && g.ConceptoId == conceptoId)
            .OrderByDescending(g => g.Fecha)
            .ToListAsync());

    public async Task<List<AporteUsuarioDto>> GetAportePorUsuarioAsync(int anio, int mes)
    {
        var totales = await _db.Gastos
            .Where(g => g.PresupuestoMensual.Anio == anio && g.PresupuestoMensual.Mes == mes)
            .GroupBy(g => new { g.UsuarioId, g.Concepto.Tipo })
            .Select(g => new
            {
                g.Key.UsuarioId,
                g.Key.Tipo,
                Total = g.Sum(x => x.Importe),
                Cantidad = g.Count()
            })
            .ToListAsync();

        var nombres = await NombresDeUsuariosAsync(totales.Select(t => t.UsuarioId));
        return totales
            .Select(t => new AporteUsuarioDto
            {
                UsuarioNombre = nombres.GetValueOrDefault(t.UsuarioId, ""),
                Tipo = t.Tipo,
                Total = t.Total,
                CantidadMovimientos = t.Cantidad
            })
            .OrderBy(a => a.UsuarioNombre)
            .ToList();
    }
}
