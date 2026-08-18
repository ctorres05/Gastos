namespace BlazorApp1_Gtos.Models;

public class ConceptoRubro
{
    public int ConceptoId { get; set; }
    public int RubroId { get; set; }

    public Concepto Concepto { get; set; } = null!;
    public Rubro Rubro { get; set; } = null!;
}
