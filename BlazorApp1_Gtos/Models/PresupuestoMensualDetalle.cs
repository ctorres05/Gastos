namespace BlazorApp1_Gtos.Models;

public class PresupuestoMensualDetalle
{
    public int Id { get; set; }
    public int PresupuestoMensualId { get; set; }
    public int ConceptoId { get; set; }
    public decimal ImportePresupuestado { get; set; }

    public PresupuestoMensual PresupuestoMensual { get; set; } = null!;
    public Concepto Concepto { get; set; } = null!;
}
