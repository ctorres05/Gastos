namespace BlazorApp1_Gtos.Models;

public class Concepto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public TipoConcepto Tipo { get; set; }
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;

    // Deuda: egreso que hay que pagar completo en el mes (cuota, alquiler, tarjeta).
    // Lo que quede sin pagar se informa como pendiente y, terminado el mes, como impago.
    // Solo tiene sentido en egresos; el servidor lo fuerza a false en ingresos.
    public bool EsDeuda { get; set; }

    // Día del mes en que vence la deuda (1 a 31). Opcional; solo para deudas.
    public int? DiaVencimiento { get; set; }
    public DateTime FechaAlta { get; set; } = DateTime.UtcNow;

    // [JsonIgnore]: lista inversa que ninguna pantalla usa; no se manda al navegador.
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<PresupuestoMensualDetalle> Detalles { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Gasto> Gastos { get; set; } = [];
    public ICollection<ConceptoRubro> Rubros { get; set; } = [];
}
