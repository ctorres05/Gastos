namespace BlazorApp1_Gtos.Models;

public class EvolucionPresupuestoPersonalDto
{
    public int Mes { get; set; }
    public int Anio { get; set; }
    public decimal TotalObjetivo { get; set; }
    public decimal TotalActual { get; set; }
}

public class ComparativoIngresosDto
{
    public int Mes { get; set; }
    public int Anio { get; set; }
    public decimal TotalPagado { get; set; }
    public decimal TotalIngresos { get; set; }
}

public enum EstadoPresupuestoPersonal
{
    Activo,
    Completado,
    Cancelado
}

public class PresupuestoPersonal
{
    public int Id { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal MontoObjetivo { get; set; }
    public decimal MontoActual { get; set; }
    public int Mes { get; set; }
    public int Anio { get; set; }
    public EstadoPresupuestoPersonal Estado { get; set; } = EstadoPresupuestoPersonal.Activo;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaActualizacion { get; set; }

    public ApplicationUser Usuario { get; set; } = null!;
}
