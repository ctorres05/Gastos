namespace BlazorApp1_Gtos.Models;

public class Concepto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public TipoConcepto Tipo { get; set; }
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.UtcNow;

    public ICollection<PresupuestoMensualDetalle> Detalles { get; set; } = [];
    public ICollection<Gasto> Gastos { get; set; } = [];
    public ICollection<ConceptoRubro> Rubros { get; set; } = [];
}
