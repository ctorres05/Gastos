namespace BlazorApp1_Gtos.Models;

/// <summary>
/// Cuánto de las deudas de un mes se pagó dentro de ese mes. Lo pagado de más en una
/// deuda no compensa lo que falta en otra: cada una cuenta como mucho su previsto.
/// </summary>
public class CumplimientoDeudasMesDto
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public decimal Previsto { get; set; }
    public decimal Pagado { get; set; }
    public int CantidadImpagas { get; set; }
    public bool EnCurso { get; set; }

    public bool TieneDeudas => Previsto > 0;
    public decimal Porcentaje => Previsto > 0 ? Math.Round(Pagado / Previsto * 100, 0) : 0;
}
