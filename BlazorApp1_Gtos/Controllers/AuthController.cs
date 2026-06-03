using BlazorApp1_Gtos.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BlazorApp1_Gtos.Controllers;

[Route("auth")]
public class AuthController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _config;

    public AuthController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, IConfiguration config)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _config = config;
    }

    private bool EmailEstaAutorizado(string email)
    {
        var autorizados = _config.GetSection("EmailsAutorizados").Get<List<string>>() ?? [];
        return autorizados.Count == 0
            || autorizados.Any(e => e.Equals(email, StringComparison.OrdinalIgnoreCase));
    }

    // POST /auth/login — login por email/contraseña
    [HttpPost("login")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl)
    {
        if (!EmailEstaAutorizado(email))
            return Redirect("/login?error=Email no autorizado para acceder a esta aplicación.");

        var result = await _signInManager.PasswordSignInAsync(email, password, isPersistent: true, lockoutOnFailure: false);

        if (result.Succeeded)
            return Redirect(string.IsNullOrEmpty(returnUrl) ? "/" : returnUrl);

        var encodedReturnUrl = string.IsNullOrEmpty(returnUrl) ? "" : $"&returnUrl={Uri.EscapeDataString(returnUrl)}";
        return Redirect($"/login?error=Credenciales incorrectas.{encodedReturnUrl}");
    }

    // GET /auth/login-directo — usado tras el registro desde Blazor
    [HttpGet("login-directo")]
    public async Task<IActionResult> LoginDirecto(string email, string password)
    {
        var result = await _signInManager.PasswordSignInAsync(email, password, isPersistent: false, lockoutOnFailure: false);
        if (result.Succeeded)
            return Redirect("/");
        return Redirect("/login?error=Error al iniciar sesión tras el registro.");
    }

    // GET /auth/google-login — redirige al proveedor Google
    [HttpGet("google-login")]
    public IActionResult GoogleLogin(string? returnUrl)
    {
        var redirectUrl = $"{Request.Scheme}://{Request.Host}/auth/google-callback";
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(
            GoogleDefaults.AuthenticationScheme, redirectUrl);
        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    // GET /auth/google-callback — callback de Google
    [HttpGet("google-callback")]
    public async Task<IActionResult> GoogleCallback(string? returnUrl)
    {
        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info is null)
            return Redirect("/login?error=Error al autenticar con Google.");

        // Intentar login con cuenta existente vinculada a Google
        var result = await _signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, info.ProviderKey, isPersistent: true, bypassTwoFactor: true);

        if (result.Succeeded)
            return Redirect(string.IsNullOrEmpty(returnUrl) ? "/" : returnUrl);

        // Si no tiene cuenta, crearla automáticamente
        var email = info.Principal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? "";
        var nombre = info.Principal.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? email;

        if (string.IsNullOrEmpty(email))
            return Redirect("/login?error=No se pudo obtener el email de Google.");

        if (!EmailEstaAutorizado(email))
            return Redirect("/login?error=Tu cuenta de Google no está autorizada para acceder a esta aplicación.");

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                NombreCompleto = nombre,
                GoogleId = info.ProviderKey,
                Activo = true,
                EmailConfirmed = true
            };
            var createResult = await _userManager.CreateAsync(user);
            if (!createResult.Succeeded)
                return Redirect("/login?error=Error al crear usuario.");
        }

        await _userManager.AddLoginAsync(user, info);
        await _signInManager.SignInAsync(user, isPersistent: true);

        return Redirect(string.IsNullOrEmpty(returnUrl) ? "/" : returnUrl);
    }

    // POST /auth/logout
    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return Redirect("/login");
    }

    // GET /auth/logout (para links directos)
    [HttpGet("logout")]
    public async Task<IActionResult> LogoutGet()
    {
        await _signInManager.SignOutAsync();
        return Redirect("/login");
    }
}
