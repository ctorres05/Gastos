namespace BlazorApp1_Gtos.Models;

public class Rubro
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.UtcNow;

    public ICollection<ConceptoRubro> Conceptos { get; set; } = [];
}
