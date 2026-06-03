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
        await _db.Gastos
            .Include(g => g.Concepto)
            .Include(g => g.Usuario)
            .Include(g => g.PresupuestoMensual)
            .Where(g => g.PresupuestoMensual.Anio == anio && g.PresupuestoMensual.Mes == mes)
            .OrderByDescending(g => g.Fecha)
            .ThenBy(g => g.Concepto.Nombre)
            .ToListAsync();

    public async Task<Gasto?> GetByIdAsync(int id) =>
        await _db.Gastos
            .Include(g => g.Concepto)
            .Include(g => g.Usuario)
            .FirstOrDefaultAsync(g => g.Id == id);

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
        _db.Gastos.Update(gasto);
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
        await _db.Gastos
            .Include(g => g.Concepto)
            .Include(g => g.Usuario)
            .Include(g => g.PresupuestoMensual)
            .Where(g => g.PresupuestoMensual.Anio == anio
                     && g.PresupuestoMensual.Mes == mes
                     && g.ConceptoId == conceptoId)
            .OrderByDescending(g => g.Fecha)
            .ToListAsync();

    public async Task<List<AporteUsuarioDto>> GetAportePorUsuarioAsync(int anio, int mes) =>
        await _db.Gastos
            .Include(g => g.Usuario)
            .Include(g => g.Concepto)
            .Where(g => g.PresupuestoMensual.Anio == anio && g.PresupuestoMensual.Mes == mes)
            .GroupBy(g => new { g.UsuarioId, g.Usuario.NombreCompleto, g.Concepto.Tipo })
            .Select(g => new AporteUsuarioDto
            {
                UsuarioNombre = g.Key.NombreCompleto,
                Tipo = g.Key.Tipo,
                Total = g.Sum(x => x.Importe),
                CantidadMovimientos = g.Count()
            })
            .OrderBy(a => a.UsuarioNombre)
            .ToListAsync();
}
