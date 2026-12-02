using BlazorApp1_Gtos.Client.Api;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// Arranque de la interfaz en el navegador. Las pantallas no tocan la base:
// llaman a la API del servidor (/api/*) a través de los clientes de Api/Clientes.cs.
var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Mismo origen que el servidor: el navegador manda solo la cookie de sesión.
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

builder.Services.AddScoped<ConceptoApi>();
builder.Services.AddScoped<RubroApi>();
builder.Services.AddScoped<GastoApi>();
builder.Services.AddScoped<PresupuestoApi>();
builder.Services.AddScoped<PresupuestoPersonalApi>();
builder.Services.AddScoped<SeguimientoApi>();
builder.Services.AddScoped<UsuarioApi>();

await builder.Build().RunAsync();
