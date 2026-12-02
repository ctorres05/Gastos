namespace BlazorApp1_Gtos.Models;

public class ConceptoAsignacionRubroDto
{
    public int ConceptoId { get; set; }
    public string ConceptoNombre { get; set; } = string.Empty;
    public TipoConcepto Tipo { get; set; }
    public bool Activo { get; set; }
    public bool Asignado { get; set; }
}
