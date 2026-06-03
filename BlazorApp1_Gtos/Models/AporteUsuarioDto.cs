namespace BlazorApp1_Gtos.Models;

public class AporteUsuarioDto
{
    public string UsuarioNombre { get; set; } = "";
    public TipoConcepto Tipo { get; set; }
    public decimal Total { get; set; }
    public int CantidadMovimientos { get; set; }
}
