namespace BlazorApp1_Gtos.Models;

public class ResumenConceptoDto
{
    public string ConceptoNombre { get; set; } = "";
    public TipoConcepto Tipo { get; set; }
    public bool EsDeuda { get; set; }
    public decimal Presupuestado { get; set; }
    public decimal Gastado { get; set; }
    public decimal Diferencia { get; set; }
    public decimal PorcentajeEjecucion { get; set; }
}
