using BlazorApp1_Gtos.Models;
using BlazorApp1_Gtos.Data;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1_Gtos.Services;

public class ConceptoService
{
    private readonly ApplicationDbContext _db;

    public ConceptoService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Concepto>> GetAllAsync(bool? soloActivos = null)
    {
        var query = _db.Conceptos
            .Include(c => c.Rubros)
                .ThenInclude(cr => cr.Rubro)
            .AsQueryable();

        if (soloActivos.HasValue)
            query = query.Where(c => c.Activo == soloActivos.Value);

        return await query.OrderBy(c => c.Tipo).ThenBy(c => c.Nombre).ToListAsync();
    }

    public async Task<Concepto?> GetByIdAsync(int id) =>
        await _db.Conceptos
            .Include(c => c.Rubros)
                .ThenInclude(cr => cr.Rubro)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<bool> ExisteNombreAsync(string nombre, int? excludeId = null)
    {
        var query = _db.Conceptos.Where(c => c.Nombre.ToLower() == nombre.ToLower());
        if (excludeId.HasValue)
            query = query.Where(c => c.Id != excludeId.Value);
        return await query.AnyAsync();
    }

    // Reglas de deuda: solo egresos pueden ser deuda, y el vencimiento solo vale en deudas.
    private static void NormalizarDeuda(Concepto concepto)
    {
        if (concepto.Tipo != TipoConcepto.Egreso)
            concepto.EsDeuda = false;
        if (!concepto.EsDeuda)
            concepto.DiaVencimiento = null;
        if (concepto.DiaVencimiento is < 1 or > 31)
            throw new InvalidOperationException("El día de vencimiento debe estar entre 1 y 31.");
    }

    public async Task<Concepto> CreateAsync(Concepto concepto)
    {
        NormalizarDeuda(concepto);
        concepto.FechaAlta = DateTime.UtcNow;
        _db.Conceptos.Add(concepto);
        await _db.SaveChangesAsync();
        return concepto;
    }

    public async Task UpdateAsync(Concepto concepto)
    {
        // La entidad llega del navegador (JSON): se copian solo los campos editables sobre la
        // que está en la base, así no se pisan relaciones ni datos que el cliente no debe cambiar.
        var existente = await _db.Conceptos.FindAsync(concepto.Id)
            ?? throw new InvalidOperationException("El concepto ya no existe.");
        NormalizarDeuda(concepto);
        existente.EsDeuda = concepto.EsDeuda;
        existente.DiaVencimiento = concepto.DiaVencimiento;
        existente.Nombre = concepto.Nombre;
        existente.Tipo = concepto.Tipo;
        existente.Descripcion = concepto.Descripcion;
        existente.Activo = concepto.Activo;
        await _db.SaveChangesAsync();
    }

    public async Task<bool> ToggleActivoAsync(int id)
    {
        var concepto = await _db.Conceptos.FindAsync(id);
        if (concepto is null) return false;
        concepto.Activo = !concepto.Activo;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> TieneGastosAsync(int id) =>
        await _db.Gastos.AnyAsync(g => g.ConceptoId == id);

    public async Task ActualizarRubrosAsync(int conceptoId, IEnumerable<int> rubroIds)
    {
        var actuales = await _db.ConceptoRubros
            .Where(cr => cr.ConceptoId == conceptoId)
            .ToListAsync();

        _db.ConceptoRubros.RemoveRange(actuales);

        foreach (var rubroId in rubroIds)
        {
            _db.ConceptoRubros.Add(new ConceptoRubro
            {
                ConceptoId = conceptoId,
                RubroId = rubroId
            });
        }

        await _db.SaveChangesAsync();
    }
}
