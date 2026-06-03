using Microsoft.AspNetCore.Identity;

namespace BlazorApp1_Gtos.Models;

public class ApplicationUser : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string? GoogleId { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.UtcNow;

    public ICollection<Gasto> Gastos { get; set; } = [];
}
