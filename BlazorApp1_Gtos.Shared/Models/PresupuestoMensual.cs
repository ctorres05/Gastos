namespace BlazorApp1_Gtos.Models;

public class PresupuestoMensual
{
    public int Id { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string? Observacion { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public ICollection<PresupuestoMensualDetalle> Detalles { get; set; } = [];
    // [JsonIgnore]: lista inversa que ninguna pantalla usa; no se manda al navegador.
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Gasto> Gastos { get; set; } = [];
}
