using BlazorApp1_Gtos.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1_Gtos.Services;

public class UsuarioService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsuarioService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<List<UsuarioDto>> GetAllAsync() =>
        await _userManager.Users
            .OrderBy(u => u.NombreCompleto)
            .Select(u => new UsuarioDto
            {
                Id = u.Id,
                NombreCompleto = u.NombreCompleto,
                Email = u.Email,
                ConGoogle = u.GoogleId != null && u.GoogleId != "",
                Activo = u.Activo,
                FechaAlta = u.FechaAlta
            })
            .ToListAsync();

    public async Task<bool> ToggleActivoAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return false;

        user.Activo = !user.Activo;
        await _userManager.UpdateAsync(user);
        return user.Activo;
    }
}
