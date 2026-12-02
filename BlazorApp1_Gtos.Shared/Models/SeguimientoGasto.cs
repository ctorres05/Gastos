namespace BlazorApp1_Gtos.Models;

public class SeguimientoGasto
{
    public int Id { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public string ConceptosSeleccionados { get; set; } = string.Empty;
    public int CantidadMeses { get; set; } = 6;
    public DateTime FechaActualizacion { get; set; } = DateTime.UtcNow;
}

public class SeguimientoMensualDto
{
    public int Mes { get; set; }
    public int Anio { get; set; }
    public decimal TotalPresupuestado { get; set; }
    public decimal TotalGastado { get; set; }
}
