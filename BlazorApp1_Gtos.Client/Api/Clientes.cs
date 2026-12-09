using BlazorApp1_Gtos.Models;
using Microsoft.AspNetCore.Components;

namespace BlazorApp1_Gtos.Client.Api;

// Clientes de la API, uno por servicio del servidor (Services/*.cs).
// Tienen los mismos métodos y firmas que el servicio, así las pantallas no cambian:
// solo inyectan XxxApi en lugar de XxxService. Las rutas están en Api/ApiEndpoints.cs del servidor.

public class ConceptoApi(HttpClient http, NavigationManager nav) : ApiBase(http, nav)
{
    private const string B = "api/conceptos";

    public Task<List<Concepto>> GetAllAsync(bool? soloActivos = null) =>
        GetAsync<List<Concepto>>(B + Query(Q("soloActivos", soloActivos)));
    public Task<Concepto?> GetByIdAsync(int id) => GetAsync<Concepto?>($"{B}/{id}");
    public Task<bool> ExisteNombreAsync(string nombre, int? excludeId = null) =>
        GetAsync<bool>($"{B}/existe-nombre" + Query(Q("nombre", nombre), Q("excludeId", excludeId)));
    public Task<Concepto> CreateAsync(Concepto concepto) => PostAsync<Concepto>(B, concepto);
    public Task UpdateAsync(Concepto concepto) => PutAsync($"{B}/{concepto.Id}", concepto);
    public Task<bool> ToggleActivoAsync(int id) => PostAsync<bool>($"{B}/{id}/toggle-activo");
    public Task<bool> TieneGastosAsync(int id) => GetAsync<bool>($"{B}/{id}/tiene-gastos");
    public Task ActualizarRubrosAsync(int conceptoId, IEnumerable<int> rubroIds) =>
        PutAsync($"{B}/{conceptoId}/rubros", rubroIds.ToList());
}

public class RubroApi(HttpClient http, NavigationManager nav) : ApiBase(http, nav)
{
    private const string B = "api/rubros";

    public Task<List<Rubro>> GetAllAsync(bool? soloActivos = null) =>
        GetAsync<List<Rubro>>(B + Query(Q("soloActivos", soloActivos)));
    public Task<Rubro?> GetByIdAsync(int id) => GetAsync<Rubro?>($"{B}/{id}");
    public Task<bool> ExisteNombreAsync(string nombre, int? excludeId = null) =>
        GetAsync<bool>($"{B}/existe-nombre" + Query(Q("nombre", nombre), Q("excludeId", excludeId)));
    public Task<Rubro> CreateAsync(Rubro rubro) => PostAsync<Rubro>(B, rubro);
    public Task UpdateAsync(Rubro rubro) => PutAsync($"{B}/{rubro.Id}", rubro);
    public Task<bool> ToggleActivoAsync(int id) => PostAsync<bool>($"{B}/{id}/toggle-activo");
    public Task<List<ConceptoAsignacionRubroDto>> GetConceptosConAsignacionAsync(int rubroId) =>
        GetAsync<List<ConceptoAsignacionRubroDto>>($"{B}/{rubroId}/conceptos-asignacion");
    public Task<bool> ToggleConceptoAsync(int rubroId, int conceptoId) =>
        PostAsync<bool>($"{B}/{rubroId}/conceptos/{conceptoId}/toggle");
}

public class GastoApi(HttpClient http, NavigationManager nav) : ApiBase(http, nav)
{
    private const string B = "api/gastos";

    public Task<List<Gasto>> GetByPeriodoAsync(int anio, int mes) =>
        GetAsync<List<Gasto>>(B + Query(Q("anio", anio), Q("mes", mes)));
    public Task<Gasto?> GetByIdAsync(int id) => GetAsync<Gasto?>($"{B}/{id}");
    public Task<decimal> GetTotalGastadoConceptoAsync(int presupuestoMensualId, int conceptoId) =>
        GetAsync<decimal>($"{B}/total-concepto" + Query(Q("presupuestoMensualId", presupuestoMensualId), Q("conceptoId", conceptoId)));
    public Task<decimal> GetTotalGastadoConceptoSinGastoAsync(int presupuestoMensualId, int conceptoId, int excluirGastoId) =>
        GetAsync<decimal>($"{B}/total-concepto" + Query(Q("presupuestoMensualId", presupuestoMensualId), Q("conceptoId", conceptoId), Q("excluirGastoId", excluirGastoId)));
    public Task<Gasto> CrearAsync(Gasto gasto) => PostAsync<Gasto>(B, gasto);
    public Task ActualizarAsync(Gasto gasto) => PutAsync($"{B}/{gasto.Id}", gasto);
    public Task EliminarAsync(int id) => DeleteAsync($"{B}/{id}");
    public Task<List<Gasto>> GetByPeriodoYConceptoAsync(int anio, int mes, int conceptoId) =>
        GetAsync<List<Gasto>>($"{B}/por-concepto" + Query(Q("anio", anio), Q("mes", mes), Q("conceptoId", conceptoId)));
    public Task<List<AporteUsuarioDto>> GetAportePorUsuarioAsync(int anio, int mes) =>
        GetAsync<List<AporteUsuarioDto>>($"{B}/aporte-usuarios" + Query(Q("anio", anio), Q("mes", mes)));
}

public class PresupuestoApi(HttpClient http, NavigationManager nav) : ApiBase(http, nav)
{
    private const string B = "api/presupuestos";

    public Task<PresupuestoMensual?> GetByPeriodoAsync(int anio, int mes) =>
        GetAsync<PresupuestoMensual?>($"{B}/periodo" + Query(Q("anio", anio), Q("mes", mes)));
    public Task<List<PresupuestoMensual>> GetAllAsync() => GetAsync<List<PresupuestoMensual>>(B);
    public Task<bool> ExistePeriodoAsync(int anio, int mes) =>
        GetAsync<bool>($"{B}/existe-periodo" + Query(Q("anio", anio), Q("mes", mes)));
    public Task<PresupuestoMensual> CrearAsync(int anio, int mes, string? observacion, List<PresupuestoMensualDetalle> detalles) =>
        PostAsync<PresupuestoMensual>(B, new NuevoPresupuestoRequest(anio, mes, observacion, detalles));
    public Task ActualizarDetallesAsync(int presupuestoId, List<PresupuestoMensualDetalle> detallesNuevos) =>
        PutAsync($"{B}/{presupuestoId}/detalles", detallesNuevos);
    public Task ActualizarObservacionAsync(int presupuestoId, string? observacion) =>
        PutAsync($"{B}/{presupuestoId}/observacion", new ObservacionRequest(observacion));
    public Task<PresupuestoMensual?> GetMesAnteriorAsync(int anio, int mes) =>
        GetAsync<PresupuestoMensual?>($"{B}/mes-anterior" + Query(Q("anio", anio), Q("mes", mes)));
    public Task<PresupuestoMensual?> GetByIdAsync(int id) => GetAsync<PresupuestoMensual?>($"{B}/{id}");
    public Task<List<ResumenConceptoDto>> GetResumenMensualAsync(int anio, int mes) =>
        GetAsync<List<ResumenConceptoDto>>($"{B}/resumen-mensual" + Query(Q("anio", anio), Q("mes", mes)));
    public Task<List<ComparativoMesDto>> GetComparativoAnualAsync(int anio) =>
        GetAsync<List<ComparativoMesDto>>($"{B}/comparativo-anual" + Query(Q("anio", anio)));
    public Task<List<ResumenRubroDto>> GetResumenPorRubroAsync(int anio, int mes) =>
        GetAsync<List<ResumenRubroDto>>($"{B}/resumen-rubros" + Query(Q("anio", anio), Q("mes", mes)));
    public Task<List<DeudaMesDto>> GetDeudasAsync(int anio, int mes) =>
        GetAsync<List<DeudaMesDto>>($"{B}/deudas" + Query(Q("anio", anio), Q("mes", mes)));
    public Task<List<DeudaMesDto>> GetDeudasAnioAsync(int anio) =>
        GetAsync<List<DeudaMesDto>>($"{B}/deudas-anio" + Query(Q("anio", anio)));
    public Task<List<CumplimientoDeudasMesDto>> GetCumplimientoDeudasAsync(int meses) =>
        GetAsync<List<CumplimientoDeudasMesDto>>($"{B}/cumplimiento-deudas" + Query(Q("meses", meses)));
}

public class PresupuestoPersonalApi(HttpClient http, NavigationManager nav) : ApiBase(http, nav)
{
    private const string B = "api/presupuesto-personal";

    public Task<List<PresupuestoPersonal>> GetAllByUserAsync(int? anio = null, int? mes = null) =>
        GetAsync<List<PresupuestoPersonal>>(B + Query(Q("anio", anio), Q("mes", mes)));
    public Task<PresupuestoPersonal?> GetByIdAsync(int id) => GetAsync<PresupuestoPersonal?>($"{B}/{id}");
    public Task<bool> ExisteNombreAsync(string nombre, int mes, int anio, int? excludeId = null) =>
        GetAsync<bool>($"{B}/existe-nombre" + Query(Q("nombre", nombre), Q("mes", mes), Q("anio", anio), Q("excludeId", excludeId)));
    public Task<PresupuestoPersonal> CrearAsync(PresupuestoPersonal presupuesto) =>
        PostAsync<PresupuestoPersonal>(B, presupuesto);
    public Task ActualizarAsync(PresupuestoPersonal presupuesto) => PutAsync($"{B}/{presupuesto.Id}", presupuesto);
    public Task<bool> EliminarAsync(int id) => DeleteAsync<bool>($"{B}/{id}");
    public Task RegistrarAvanceAsync(int id, decimal nuevoMontoActual) =>
        PostAsync($"{B}/{id}/avance", new AvanceRequest(nuevoMontoActual));
    public Task<List<EvolucionPresupuestoPersonalDto>> GetEvolucionMensualAsync() =>
        GetAsync<List<EvolucionPresupuestoPersonalDto>>($"{B}/evolucion");
    public Task<List<ComparativoIngresosDto>> GetComparativoIngresosMensualAsync() =>
        GetAsync<List<ComparativoIngresosDto>>($"{B}/comparativo-ingresos");
    public Task<int> CopiarDelMesAnteriorAsync(int anio, int mes) =>
        PostAsync<int>($"{B}/copiar-mes-anterior" + Query(Q("anio", anio), Q("mes", mes)));
}

public class SeguimientoApi(HttpClient http, NavigationManager nav) : ApiBase(http, nav)
{
    private const string B = "api/seguimiento";

    public Task<SeguimientoGasto?> GetConfigAsync() => GetAsync<SeguimientoGasto?>($"{B}/config");
    public Task GuardarConfigAsync(List<int> conceptoIds, int cantidadMeses) =>
        PutAsync($"{B}/config", new ConfigSeguimientoRequest(conceptoIds, cantidadMeses));
    public Task<List<SeguimientoMensualDto>> GetSeguimientoAsync(List<int> conceptoIds, int cantidadMeses) =>
        GetAsync<List<SeguimientoMensualDto>>($"{B}/series"
            + Query([.. conceptoIds.Select(id => Q("conceptoIds", id)), Q("cantidadMeses", cantidadMeses)]));
}

public class UsuarioApi(HttpClient http, NavigationManager nav) : ApiBase(http, nav)
{
    private const string B = "api/usuarios";

    public Task<List<UsuarioDto>> GetAllAsync() => GetAsync<List<UsuarioDto>>(B);
    public Task<bool> ToggleActivoAsync(string userId) =>
        PostAsync<bool>($"{B}/{Uri.EscapeDataString(userId)}/toggle-activo");
}
