using System.Security.Claims;
using BlazorApp1_Gtos.Data;
using BlazorApp1_Gtos.Models;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1_Gtos.Services;

public class PresupuestoPersonalService
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PresupuestoPersonalService(ApplicationDbContext db, IHttpContextAccessor httpContextAccessor)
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
            // PostgreSQL: EF Core EnsureCreated() en Program.cs ya crea todo
            // No se necesita SQL manual
            return;
        }

        // SQLite: lógica legacy de migración manual
        await _db.Database.EnsureCreatedAsync();

        await _db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS PresupuestosPersonales (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UsuarioId TEXT NOT NULL,
                Nombre TEXT NOT NULL,
                Descripcion TEXT,
                MontoObjetivo REAL NOT NULL,
                MontoActual REAL NOT NULL DEFAULT 0,
                Mes INTEGER NOT NULL DEFAULT 0,
                Anio INTEGER NOT NULL DEFAULT 0,
                Estado INTEGER NOT NULL DEFAULT 0,
                FechaCreacion TEXT NOT NULL,
                FechaActualizacion TEXT,
                FOREIGN KEY (UsuarioId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
            )");

        var columnasExistentes = new List<string>();
        try
        {
            using var cmd = _db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "PRAGMA table_info(PresupuestosPersonales)";
            await _db.Database.OpenConnectionAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                columnasExistentes.Add(reader.GetString(1));
            await _db.Database.CloseConnectionAsync();
        }
        catch { }

        if (!columnasExistentes.Contains("Mes"))
        {
            await _db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE PresupuestosPersonales ADD COLUMN Mes INTEGER NOT NULL DEFAULT 0");
        }

        if (!columnasExistentes.Contains("Anio"))
        {
            await _db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE PresupuestosPersonales ADD COLUMN Anio INTEGER NOT NULL DEFAULT 0");
        }

        if (columnasExistentes.Contains("FechaInicio"))
        {
            await _db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF");

            await _db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE PresupuestosPersonales_temp (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UsuarioId TEXT NOT NULL,
                    Nombre TEXT NOT NULL,
                    Descripcion TEXT,
                    MontoObjetivo REAL NOT NULL,
                    MontoActual REAL NOT NULL DEFAULT 0,
                    Mes INTEGER NOT NULL DEFAULT 0,
                    Anio INTEGER NOT NULL DEFAULT 0,
                    Estado INTEGER NOT NULL DEFAULT 0,
                    FechaCreacion TEXT NOT NULL,
                    FechaActualizacion TEXT,
                    FOREIGN KEY (UsuarioId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
                )");

            await _db.Database.ExecuteSqlRawAsync(@"
                INSERT INTO PresupuestosPersonales_temp
                    (Id, UsuarioId, Nombre, Descripcion, MontoObjetivo, MontoActual,
                     Mes, Anio, Estado, FechaCreacion, FechaActualizacion)
                SELECT Id, UsuarioId, Nombre, Descripcion, MontoObjetivo, MontoActual,
                       COALESCE(Mes, 0), COALESCE(Anio, 0), Estado, FechaCreacion, FechaActualizacion
                FROM PresupuestosPersonales");

            await _db.Database.ExecuteSqlRawAsync("DROP TABLE PresupuestosPersonales");
            await _db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE PresupuestosPersonales_temp RENAME TO PresupuestosPersonales");
            await _db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON");
        }

        await _db.Database.ExecuteSqlRawAsync(@"
            CREATE INDEX IF NOT EXISTS IX_PresupuestosPersonales_UsuarioId
            ON PresupuestosPersonales (UsuarioId)");

        await _db.Database.ExecuteSqlRawAsync(@"
            CREATE INDEX IF NOT EXISTS IX_PresupuestosPersonales_Estado
            ON PresupuestosPersonales (Estado)");

        await _db.Database.ExecuteSqlRawAsync(@"
            CREATE INDEX IF NOT EXISTS IX_PresupuestosPersonales_AnioMes
            ON PresupuestosPersonales (Anio, Mes)");
    }

    public async Task<List<PresupuestoPersonal>> GetAllByUserAsync(int? anio = null, int? mes = null)
    {
        var usuarioId = GetUsuarioId();
        var query = _db.PresupuestosPersonales
            .Where(p => p.UsuarioId == usuarioId);

        if (anio.HasValue)
            query = query.Where(p => p.Anio == anio.Value);
        if (mes.HasValue)
            query = query.Where(p => p.Mes == mes.Value);

        return await query
            .OrderByDescending(p => p.Anio)
            .ThenByDescending(p => p.Mes)
            .ThenBy(p => p.Nombre)
            .ToListAsync();
    }

    public async Task<PresupuestoPersonal?> GetByIdAsync(int id)
    {
        var usuarioId = GetUsuarioId();
        return await _db.PresupuestosPersonales
            .FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId);
    }

    public async Task<bool> ExisteNombreAsync(string nombre, int mes, int anio, int? excludeId = null)
    {
        var usuarioId = GetUsuarioId();
        var query = _db.PresupuestosPersonales
            .Where(p => p.UsuarioId == usuarioId
                && p.Mes == mes
                && p.Anio == anio
                && p.Nombre.ToLower() == nombre.ToLower());

        if (excludeId.HasValue)
            query = query.Where(p => p.Id != excludeId.Value);

        return await query.AnyAsync();
    }

    public async Task<PresupuestoPersonal> CrearAsync(PresupuestoPersonal presupuesto)
    {
        presupuesto.UsuarioId = GetUsuarioId();
        presupuesto.FechaCreacion = DateTime.UtcNow;
        presupuesto.Estado = EstadoPresupuestoPersonal.Activo;
        _db.PresupuestosPersonales.Add(presupuesto);
        await _db.SaveChangesAsync();
        return presupuesto;
    }

    public async Task ActualizarAsync(PresupuestoPersonal presupuesto)
    {
        var usuarioId = GetUsuarioId();
        if (presupuesto.UsuarioId != usuarioId)
            throw new InvalidOperationException("No puedes editar un presupuesto que no te pertenece.");

        presupuesto.FechaActualizacion = DateTime.UtcNow;
        _db.PresupuestosPersonales.Update(presupuesto);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> EliminarAsync(int id)
    {
        var usuarioId = GetUsuarioId();
        var presupuesto = await _db.PresupuestosPersonales
            .FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId);

        if (presupuesto is null) return false;

        _db.PresupuestosPersonales.Remove(presupuesto);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task RegistrarAvanceAsync(int id, decimal nuevoMontoActual)
    {
        var usuarioId = GetUsuarioId();
        var presupuesto = await _db.PresupuestosPersonales
            .FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId);

        if (presupuesto is null)
            throw new InvalidOperationException("Presupuesto no encontrado.");

        presupuesto.MontoActual = nuevoMontoActual;
        presupuesto.FechaActualizacion = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<List<EvolucionPresupuestoPersonalDto>> GetEvolucionMensualAsync()
    {
        var usuarioId = GetUsuarioId();
        var hoy = DateTime.Now;
        var resultados = new List<EvolucionPresupuestoPersonalDto>();

        for (int i = 5; i >= 0; i--)
        {
            var fecha = hoy.AddMonths(-i);
            var mes = fecha.Month;
            var anio = fecha.Year;

            var presupuestos = await _db.PresupuestosPersonales
                .Where(p => p.UsuarioId == usuarioId && p.Anio == anio && p.Mes == mes)
                .ToListAsync();

            resultados.Add(new EvolucionPresupuestoPersonalDto
            {
                Mes = mes,
                Anio = anio,
                TotalObjetivo = presupuestos.Sum(p => p.MontoObjetivo),
                TotalActual = presupuestos.Sum(p => p.MontoActual),
            });
        }

        return resultados;
    }

    public async Task<List<ComparativoIngresosDto>> GetComparativoIngresosMensualAsync()
    {
        var usuarioId = GetUsuarioId();
        var hoy = DateTime.Now;
        var inicio = hoy.AddMonths(-5);

        var ingresosPorMes = await _db.Gastos
            .Where(g => g.UsuarioId == usuarioId
                     && g.Concepto.Tipo == TipoConcepto.Ingreso
                     && (g.PresupuestoMensual.Anio > inicio.Year
                         || (g.PresupuestoMensual.Anio == inicio.Year && g.PresupuestoMensual.Mes >= inicio.Month)))
            .GroupBy(g => new { g.PresupuestoMensual.Anio, g.PresupuestoMensual.Mes })
            .Select(g => new { g.Key.Anio, g.Key.Mes, Total = g.Sum(x => x.Importe) })
            .ToDictionaryAsync(g => (g.Anio, g.Mes), g => g.Total);

        var resultados = new List<ComparativoIngresosDto>();

        for (int i = 5; i >= 0; i--)
        {
            var fecha = hoy.AddMonths(-i);
            var mes = fecha.Month;
            var anio = fecha.Year;

            var presupuestos = await _db.PresupuestosPersonales
                .Where(p => p.UsuarioId == usuarioId && p.Anio == anio && p.Mes == mes)
                .ToListAsync();

            ingresosPorMes.TryGetValue((anio, mes), out var totalIngresos);

            resultados.Add(new ComparativoIngresosDto
            {
                Mes = mes,
                Anio = anio,
                TotalPagado = presupuestos.Sum(p => p.MontoActual),
                TotalIngresos = totalIngresos,
            });
        }

        return resultados;
    }

    public async Task<int> CopiarDelMesAnteriorAsync(int anio, int mes)
    {
        var usuarioId = GetUsuarioId();

        var (anioAnt, mesAnt) = mes == 1 ? (anio - 1, 12) : (anio, mes - 1);

        var anteriores = await _db.PresupuestosPersonales
            .Where(p => p.UsuarioId == usuarioId && p.Anio == anioAnt && p.Mes == mesAnt)
            .ToListAsync();

        if (anteriores.Count == 0)
            return 0;

        var existentes = await _db.PresupuestosPersonales
            .Where(p => p.UsuarioId == usuarioId && p.Anio == anio && p.Mes == mes)
            .Select(p => p.Nombre.ToLower())
            .ToListAsync();

        var now = DateTime.UtcNow;
        var nuevos = new List<PresupuestoPersonal>();

        foreach (var a in anteriores)
        {
            if (existentes.Contains(a.Nombre.ToLower()))
                continue;

            nuevos.Add(new PresupuestoPersonal
            {
                UsuarioId = usuarioId,
                Nombre = a.Nombre,
                Descripcion = a.Descripcion,
                MontoObjetivo = a.MontoObjetivo,
                MontoActual = 0,
                Mes = mes,
                Anio = anio,
                Estado = EstadoPresupuestoPersonal.Activo,
                FechaCreacion = now,
            });
        }

        if (nuevos.Count == 0)
            return 0;

        _db.PresupuestosPersonales.AddRange(nuevos);
        await _db.SaveChangesAsync();
        return nuevos.Count;
    }
}
