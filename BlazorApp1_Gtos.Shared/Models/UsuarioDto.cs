namespace BlazorApp1_Gtos.Models;

/// <summary>
/// Datos de un usuario que pueden mostrarse en pantalla.
/// Se usa en lugar de ApplicationUser para no mandar al navegador datos de Identity
/// (hash de contraseña, sellos de seguridad, etc.).
/// </summary>
public class UsuarioDto
{
    public string Id { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool ConGoogle { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaAlta { get; set; }
}
