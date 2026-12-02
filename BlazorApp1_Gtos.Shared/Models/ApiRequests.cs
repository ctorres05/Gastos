namespace BlazorApp1_Gtos.Models;

// Cuerpos de las llamadas a la API que no son una entidad completa.

public record NuevoPresupuestoRequest(int Anio, int Mes, string? Observacion, List<PresupuestoMensualDetalle> Detalles);

public record ObservacionRequest(string? Observacion);

public record AvanceRequest(decimal MontoActual);

public record ConfigSeguimientoRequest(List<int> ConceptoIds, int CantidadMeses);
