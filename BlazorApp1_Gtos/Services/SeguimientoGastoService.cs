using System.Security.Claims;
using BlazorApp1_Gtos.Data;
using BlazorApp1_Gtos.Models;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1_Gtos.Services;

public class SeguimientoGastoService
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public SeguimientoGastoService(ApplicationDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    private string GetUsuarioId()
    {
        return _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Usuario no autenticado.");
    }

    public async Task AsegurarTablaAsync()
    {
        var isPostgres = _db.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL";

        if (isPostgres)
        {
            await _db.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS "SeguimientosGastos" (
                    "Id" SERIAL PRIMARY KEY,
                    "UsuarioId" TEXT NOT NULL,
                    "ConceptosSeleccionados" TEXT NOT NULL DEFAULT '',
                    "CantidadMeses" INTEGER NOT NULL DEFAULT 6,
                    "FechaActualizacion" TIMESTAMP NOT NULL
                );
                CREATE UNIQUE INDEX IF NOT EXISTS IX_SeguimientosGastos_UsuarioId
                    ON "SeguimientosGastos" ("UsuarioId");
                """);
        }
        else
        {
            await _db.Database.EnsureCreatedAsync();

            await _db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS SeguimientosGastos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UsuarioId TEXT NOT NULL,
                    ConceptosSeleccionados TEXT NOT NULL DEFAULT '',
                    CantidadMeses INTEGER NOT NULL DEFAULT 6,
                    FechaActualizacion TEXT NOT NULL
                )");

            await _db.Database.ExecuteSqlRawAsync(@"
                CREATE UNIQUE INDEX IF NOT EXISTS IX_SeguimientosGastos_UsuarioId
                ON SeguimientosGastos (UsuarioId)");
        }
    }

    public async Task<SeguimientoGasto?> GetConfigAsync()
    {
        var usuarioId = GetUsuarioId();
        return await _db.SeguimientosGastos
            .FirstOrDefaultAsync(s => s.UsuarioId == usuarioId);
    }

    public async Task GuardarConfigAsync(List<int> conceptoIds, int cantidadMeses)
    {
        var usuarioId = GetUsuarioId();
        var config = await _db.SeguimientosGastos
            .FirstOrDefaultAsync(s => s.UsuarioId == usuarioId);

        if (config is null)
        {
            config = new SeguimientoGasto
            {
                UsuarioId = usuarioId,
                ConceptosSeleccionados = string.Join(",", conceptoIds),
                CantidadMeses = cantidadMeses,
                FechaActualizacion = DateTime.UtcNow
            };
            _db.SeguimientosGastos.Add(config);
        }
        else
        {
            config.ConceptosSeleccionados = string.Join(",", conceptoIds);
            config.CantidadMeses = cantidadMeses;
            config.FechaActualizacion = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
    }

    public async Task<List<SeguimientoMensualDto>> GetSeguimientoAsync(List<int> conceptoIds, int cantidadMeses)
    {
        if (conceptoIds.Count == 0) return [];

        var resultados = new List<SeguimientoMensualDto>();
        var hoy = DateTime.Now;

        for (int i = cantidadMeses - 1; i >= 0; i--)
        {
            var fecha = hoy.AddMonths(-i);
            var mes = fecha.Month;
            var anio = fecha.Year;

            var presupuesto = await _db.PresupuestosMensuales
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Anio == anio && p.Mes == mes);

            decimal presupuestado = 0;
            decimal gastado = 0;

            if (presupuesto is not null)
            {
                presupuestado = presupuesto.Detalles
                    .Where(d => conceptoIds.Contains(d.ConceptoId))
                    .Sum(d => d.ImportePresupuestado);

                gastado = await _db.Gastos
                    .Where(g => g.PresupuestoMensualId == presupuesto.Id
                             && conceptoIds.Contains(g.ConceptoId))
                    .SumAsync(g => g.Importe);
            }

            resultados.Add(new SeguimientoMensualDto
            {
                Mes = mes,
                Anio = anio,
                TotalPresupuestado = presupuestado,
                TotalGastado = gastado
            });
        }

        return resultados;
    }
}
