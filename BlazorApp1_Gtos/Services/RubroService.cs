using BlazorApp1_Gtos.Data;
using BlazorApp1_Gtos.Models;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1_Gtos.Services;

public class RubroService
{
    private readonly ApplicationDbContext _db;

    public RubroService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Rubro>> GetAllAsync(bool? soloActivos = null)
    {
        var query = _db.Rubros.AsQueryable();
        if (soloActivos.HasValue)
            query = query.Where(r => r.Activo == soloActivos.Value);

        return await query
            .OrderBy(r => r.Nombre)
            .ToListAsync();
    }

    public async Task<Rubro?> GetByIdAsync(int id) =>
        await _db.Rubros
            .Include(r => r.Conceptos)
                .ThenInclude(rc => rc.Concepto)
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<bool> ExisteNombreAsync(string nombre, int? excludeId = null)
    {
        var normalizado = nombre.Trim().ToLower();
        var query = _db.Rubros.Where(r => r.Nombre.ToLower() == normalizado);

        if (excludeId.HasValue)
            query = query.Where(r => r.Id != excludeId.Value);

        return await query.AnyAsync();
    }

    public async Task<Rubro> CreateAsync(Rubro rubro)
    {
        rubro.FechaAlta = DateTime.UtcNow;
        _db.Rubros.Add(rubro);
        await _db.SaveChangesAsync();
        return rubro;
    }

    public async Task UpdateAsync(Rubro rubro)
    {
        // La entidad llega del navegador (JSON): se copian solo los campos editables sobre la
        // que está en la base, así no se pisan relaciones ni datos que el cliente no debe cambiar.
        var existente = await _db.Rubros.FindAsync(rubro.Id)
            ?? throw new InvalidOperationException("El rubro ya no existe.");
        existente.Nombre = rubro.Nombre;
        existente.Descripcion = rubro.Descripcion;
        existente.Activo = rubro.Activo;
        await _db.SaveChangesAsync();
    }

    public async Task<bool> ToggleActivoAsync(int id)
    {
        var rubro = await _db.Rubros.FindAsync(id);
        if (rubro is null) return false;

        rubro.Activo = !rubro.Activo;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<ConceptoAsignacionRubroDto>> GetConceptosConAsignacionAsync(int rubroId)
    {
        var asignados = await _db.ConceptoRubros
            .Where(cr => cr.RubroId == rubroId)
            .Select(cr => cr.ConceptoId)
            .ToListAsync();

        return await _db.Conceptos
            .OrderBy(c => c.Tipo)
            .ThenBy(c => c.Nombre)
            .Select(c => new ConceptoAsignacionRubroDto
            {
                ConceptoId = c.Id,
                ConceptoNombre = c.Nombre,
                Tipo = c.Tipo,
                Activo = c.Activo,
                Asignado = asignados.Contains(c.Id)
            })
            .ToListAsync();
    }

    public async Task<bool> ToggleConceptoAsync(int rubroId, int conceptoId)
    {
        var existente = await _db.ConceptoRubros.FindAsync(conceptoId, rubroId);
        if (existente is not null)
        {
            _db.ConceptoRubros.Remove(existente);
            await _db.SaveChangesAsync();
            return false;
        }

        var rubroExiste = await _db.Rubros.AnyAsync(r => r.Id == rubroId);
        var conceptoExiste = await _db.Conceptos.AnyAsync(c => c.Id == conceptoId);
        if (!rubroExiste || !conceptoExiste)
            return false;

        _db.ConceptoRubros.Add(new ConceptoRubro
        {
            RubroId = rubroId,
            ConceptoId = conceptoId
        });

        await _db.SaveChangesAsync();
        return true;
    }
}
