using System.Security.Claims;
using BlazorApp1_Gtos.Models;
using BlazorApp1_Gtos.Services;
using Microsoft.AspNetCore.Mvc;

namespace BlazorApp1_Gtos.Api;

/// <summary>
/// API que usa la interfaz WebAssembly. Cada endpoint llama al servicio existente;
/// la lógica de negocio sigue en Services/. Todo requiere sesión iniciada.
///
/// Convenciones:
/// - Un GET que puede no encontrar nada devuelve 200 con cuerpo "null" (el cliente recibe null).
/// - Un InvalidOperationException del servicio se devuelve como 400 con el mensaje en texto,
///   para que la pantalla lo muestre igual que antes.
/// </summary>
public static class ApiEndpoints
{
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api")
            .RequireAuthorization()
            .AddEndpointFilter<ErroresApiFilter>();

        MapConceptos(api.MapGroup("/conceptos"));
        MapRubros(api.MapGroup("/rubros"));
        MapGastos(api.MapGroup("/gastos"));
        MapPresupuestos(api.MapGroup("/presupuestos"));
        MapPresupuestoPersonal(api.MapGroup("/presupuesto-personal"));
        MapSeguimiento(api.MapGroup("/seguimiento"));
        MapUsuarios(api.MapGroup("/usuarios"));
    }

    private static void MapConceptos(RouteGroupBuilder g)
    {
        g.MapGet("/", async (ConceptoService s, bool? soloActivos) => await s.GetAllAsync(soloActivos));
        g.MapGet("/{id:int}", async (ConceptoService s, int id) => Results.Ok(await s.GetByIdAsync(id)));
        g.MapGet("/existe-nombre", async (ConceptoService s, string nombre, int? excludeId) =>
            await s.ExisteNombreAsync(nombre, excludeId));
        g.MapPost("/", async (ConceptoService s, Concepto concepto) =>
        {
            concepto.Rubros = []; // los rubros se asignan aparte (PUT /{id}/rubros)
            return await s.CreateAsync(concepto);
        });
        g.MapPut("/{id:int}", async (ConceptoService s, int id, Concepto concepto) =>
        {
            concepto.Id = id;
            await s.UpdateAsync(concepto);
        });
        g.MapPost("/{id:int}/toggle-activo", async (ConceptoService s, int id) => await s.ToggleActivoAsync(id));
        g.MapGet("/{id:int}/tiene-gastos", async (ConceptoService s, int id) => await s.TieneGastosAsync(id));
        g.MapPut("/{id:int}/rubros", async (ConceptoService s, int id, List<int> rubroIds) =>
            await s.ActualizarRubrosAsync(id, rubroIds));
    }

    private static void MapRubros(RouteGroupBuilder g)
    {
        g.MapGet("/", async (RubroService s, bool? soloActivos) => await s.GetAllAsync(soloActivos));
        g.MapGet("/{id:int}", async (RubroService s, int id) => Results.Ok(await s.GetByIdAsync(id)));
        g.MapGet("/existe-nombre", async (RubroService s, string nombre, int? excludeId) =>
            await s.ExisteNombreAsync(nombre, excludeId));
        g.MapPost("/", async (RubroService s, Rubro rubro) =>
        {
            rubro.Conceptos = [];
            return await s.CreateAsync(rubro);
        });
        g.MapPut("/{id:int}", async (RubroService s, int id, Rubro rubro) =>
        {
            rubro.Id = id;
            await s.UpdateAsync(rubro);
        });
        g.MapPost("/{id:int}/toggle-activo", async (RubroService s, int id) => await s.ToggleActivoAsync(id));
        g.MapGet("/{id:int}/conceptos-asignacion", async (RubroService s, int id) =>
            await s.GetConceptosConAsignacionAsync(id));
        g.MapPost("/{id:int}/conceptos/{conceptoId:int}/toggle", async (RubroService s, int id, int conceptoId) =>
            await s.ToggleConceptoAsync(id, conceptoId));
    }

    private static void MapGastos(RouteGroupBuilder g)
    {
        g.MapGet("/", async (GastoService s, int anio, int mes) => await s.GetByPeriodoAsync(anio, mes));
        g.MapGet("/{id:int}", async (GastoService s, int id) => Results.Ok(await s.GetByIdAsync(id)));
        g.MapGet("/total-concepto", async (GastoService s, int presupuestoMensualId, int conceptoId, int? excluirGastoId) =>
            excluirGastoId is int excluir
                ? await s.GetTotalGastadoConceptoSinGastoAsync(presupuestoMensualId, conceptoId, excluir)
                : await s.GetTotalGastadoConceptoAsync(presupuestoMensualId, conceptoId));
        g.MapPost("/", async (GastoService s, ClaimsPrincipal user, Gasto gasto) =>
        {
            // Quién carga el gasto lo decide el servidor, no el navegador.
            gasto.UsuarioId = UsuarioId(user);
            gasto.Concepto = null!;
            gasto.PresupuestoMensual = null!;
            return await s.CrearAsync(gasto);
        });
        g.MapPut("/{id:int}", async (GastoService s, int id, Gasto gasto) =>
        {
            gasto.Id = id;
            await s.ActualizarAsync(gasto);
        });
        g.MapDelete("/{id:int}", async (GastoService s, int id) => await s.EliminarAsync(id));
        g.MapGet("/por-concepto", async (GastoService s, int anio, int mes, int conceptoId) =>
            await s.GetByPeriodoYConceptoAsync(anio, mes, conceptoId));
        g.MapGet("/aporte-usuarios", async (GastoService s, int anio, int mes) =>
            await s.GetAportePorUsuarioAsync(anio, mes));
    }

    private static void MapPresupuestos(RouteGroupBuilder g)
    {
        g.MapGet("/", async (PresupuestoService s) => await s.GetAllAsync());
        g.MapGet("/{id:int}", async (PresupuestoService s, int id) => Results.Ok(await s.GetByIdAsync(id)));
        g.MapGet("/periodo", async (PresupuestoService s, int anio, int mes) =>
            Results.Ok(await s.GetByPeriodoAsync(anio, mes)));
        g.MapGet("/existe-periodo", async (PresupuestoService s, int anio, int mes) =>
            await s.ExistePeriodoAsync(anio, mes));
        g.MapGet("/mes-anterior", async (PresupuestoService s, int anio, int mes) =>
            Results.Ok(await s.GetMesAnteriorAsync(anio, mes)));
        g.MapPost("/", async (PresupuestoService s, NuevoPresupuestoRequest r) =>
            await s.CrearAsync(r.Anio, r.Mes, r.Observacion, SinNavegacion(r.Detalles)));
        g.MapPut("/{id:int}/detalles", async (PresupuestoService s, int id, List<PresupuestoMensualDetalle> detalles) =>
            await s.ActualizarDetallesAsync(id, SinNavegacion(detalles)));
        g.MapPut("/{id:int}/observacion", async (PresupuestoService s, int id, ObservacionRequest r) =>
            await s.ActualizarObservacionAsync(id, r.Observacion));
        g.MapGet("/resumen-mensual", async (PresupuestoService s, int anio, int mes) =>
            await s.GetResumenMensualAsync(anio, mes));
        g.MapGet("/comparativo-anual", async (PresupuestoService s, int anio) =>
            await s.GetComparativoAnualAsync(anio));
        g.MapGet("/resumen-rubros", async (PresupuestoService s, int anio, int mes) =>
            await s.GetResumenPorRubroAsync(anio, mes));
        g.MapGet("/deudas", async (PresupuestoService s, int anio, int mes) =>
            await s.GetDeudasAsync(anio, mes));
        g.MapGet("/deudas-anio", async (PresupuestoService s, int anio) =>
            await s.GetDeudasAnioAsync(anio));
        g.MapGet("/cumplimiento-deudas", async (PresupuestoService s, int meses) =>
            await s.GetCumplimientoDeudasAsync(meses));
    }

    private static void MapPresupuestoPersonal(RouteGroupBuilder g)
    {
        g.MapGet("/", async (PresupuestoPersonalService s, int? anio, int? mes) => await s.GetAllByUserAsync(anio, mes));
        g.MapGet("/{id:int}", async (PresupuestoPersonalService s, int id) => Results.Ok(await s.GetByIdAsync(id)));
        g.MapGet("/existe-nombre", async (PresupuestoPersonalService s, string nombre, int mes, int anio, int? excludeId) =>
            await s.ExisteNombreAsync(nombre, mes, anio, excludeId));
        g.MapPost("/", async (PresupuestoPersonalService s, PresupuestoPersonal p) => await s.CrearAsync(p));
        g.MapPut("/{id:int}", async (PresupuestoPersonalService s, int id, PresupuestoPersonal p) =>
        {
            p.Id = id;
            await s.ActualizarAsync(p);
        });
        g.MapDelete("/{id:int}", async (PresupuestoPersonalService s, int id) => await s.EliminarAsync(id));
        g.MapPost("/{id:int}/avance", async (PresupuestoPersonalService s, int id, AvanceRequest r) =>
            await s.RegistrarAvanceAsync(id, r.MontoActual));
        g.MapGet("/evolucion", async (PresupuestoPersonalService s) => await s.GetEvolucionMensualAsync());
        g.MapGet("/comparativo-ingresos", async (PresupuestoPersonalService s) =>
            await s.GetComparativoIngresosMensualAsync());
        g.MapPost("/copiar-mes-anterior", async (PresupuestoPersonalService s, int anio, int mes) =>
            await s.CopiarDelMesAnteriorAsync(anio, mes));
    }

    private static void MapSeguimiento(RouteGroupBuilder g)
    {
        g.MapGet("/config", async (SeguimientoGastoService s) => Results.Ok(await s.GetConfigAsync()));
        g.MapPut("/config", async (SeguimientoGastoService s, ConfigSeguimientoRequest r) =>
            await s.GuardarConfigAsync(r.ConceptoIds, r.CantidadMeses));
        g.MapGet("/series", async (SeguimientoGastoService s, [FromQuery] int[] conceptoIds, int cantidadMeses) =>
            await s.GetSeguimientoAsync(conceptoIds.ToList(), cantidadMeses));
    }

    private static void MapUsuarios(RouteGroupBuilder g)
    {
        g.MapGet("/", async (UsuarioService s) => await s.GetAllAsync());
        g.MapPost("/{id}/toggle-activo", async (UsuarioService s, string id) => await s.ToggleActivoAsync(id));
    }

    private static string UsuarioId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Usuario no autenticado.");

    // Los detalles llegan con el Concepto completo adentro (lo usa la pantalla).
    // Se quita para que EF no intente insertar o modificar el concepto.
    private static List<PresupuestoMensualDetalle> SinNavegacion(List<PresupuestoMensualDetalle> detalles)
    {
        foreach (var d in detalles)
        {
            d.Concepto = null!;
            d.PresupuestoMensual = null!;
        }
        return detalles;
    }
}

/// <summary>Convierte las excepciones de los servicios en respuestas HTTP entendibles por el cliente.</summary>
public class ErroresApiFilter(ILogger<ErroresApiFilter> logger) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (InvalidOperationException ex)
        {
            return Results.Text(ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error en {Ruta}", context.HttpContext.Request.Path);
            return Results.Text("Ocurrió un error en el servidor. Probá de nuevo en unos minutos.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
