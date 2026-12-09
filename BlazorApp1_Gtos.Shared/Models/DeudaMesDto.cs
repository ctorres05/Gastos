namespace BlazorApp1_Gtos.Models;

/// <summary>
/// Una deuda (concepto con EsDeuda) dentro del presupuesto de un mes:
/// cuánto había que pagar, cuánto se pagó y en qué estado está.
/// </summary>
public class DeudaMesDto
{
    public int ConceptoId { get; set; }
    public string ConceptoNombre { get; set; } = "";
    public int Anio { get; set; }
    public int Mes { get; set; }
    public decimal Previsto { get; set; }
    public decimal Pagado { get; set; }
    public int? DiaVencimiento { get; set; }

    public decimal Pendiente => Math.Max(Previsto - Pagado, 0);

    /// <summary>Fecha de vencimiento en este mes (si el día no existe, el último del mes).</summary>
    public DateTime? Vencimiento => DiaVencimiento is int dia
        ? new DateTime(Anio, Mes, Math.Clamp(dia, 1, DateTime.DaysInMonth(Anio, Mes)))
        : null;

    /// <summary>
    /// Estado a una fecha dada. Lo que no se pagó al terminar el mes queda impago en ese mes
    /// y no pasa al siguiente (el presupuesto del mes siguiente ya trae el acumulado).
    /// </summary>
    public EstadoDeuda Estado(DateTime hoy)
    {
        if (Pendiente == 0) return EstadoDeuda.Pagada;
        if (new DateTime(Anio, Mes, 1).AddMonths(1) <= hoy.Date) return EstadoDeuda.Impaga;
        if (Vencimiento is DateTime vence && vence < hoy.Date) return EstadoDeuda.Vencida;
        return Pagado > 0 ? EstadoDeuda.Parcial : EstadoDeuda.Pendiente;
    }
}

public enum EstadoDeuda
{
    Pendiente,
    Parcial,
    Vencida,
    Pagada,
    Impaga
}
