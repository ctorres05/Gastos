namespace BlazorApp1_Gtos.Models;

public class Concepto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public TipoConcepto Tipo { get; set; }
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.UtcNow;

    // [JsonIgnore]: lista inversa que ninguna pantalla usa; no se manda al navegador.
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<PresupuestoMensualDetalle> Detalles { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Gasto> Gastos { get; set; } = [];
    public ICollection<ConceptoRubro> Rubros { get; set; } = [];
}
