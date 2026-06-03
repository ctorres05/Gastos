namespace BlazorApp1_Gtos.Models;

public class Gasto
{
    public int Id { get; set; }
    public int PresupuestoMensualId { get; set; }
    public int ConceptoId { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public decimal Importe { get; set; }
    public DateTime Fecha { get; set; }
    public string? Descripcion { get; set; }
    public DateTime FechaCarga { get; set; } = DateTime.UtcNow;

    public PresupuestoMensual PresupuestoMensual { get; set; } = null!;
    public Concepto Concepto { get; set; } = null!;
    public ApplicationUser Usuario { get; set; } = null!;
}
