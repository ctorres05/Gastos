using BlazorApp1_Gtos.Api;
using BlazorApp1_Gtos.Components;
using BlazorApp1_Gtos.Data;
using BlazorApp1_Gtos.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Neon almacena las columnas de fecha como timestamp sin zona horaria.
// Npgsql 9 exige Kind=UTC para timestamptz y rechaza Kind=Unspecified al
// persistir (DbUpdateException al editar Presupuesto Personal y similares).
// Habilitar el comportamiento legacy elimina esa validacion de Kind.
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Hostings como Render y Cloud Run indican el puerto a escuchar en la variable PORT.
var puerto = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(puerto))
{
    builder.WebHost.UseUrls($"http://+:{puerto}");
}

// El proxy del hosting termina HTTPS: tomar esquema e IP originales de los encabezados X-Forwarded-*
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Entity Framework Core — PostgreSQL (local en desarrollo, Neon en produccion via env var)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = "Host=localhost;Database=sagf;Username=postgres;Password=postgres;SSL Mode=Disable;";
}
// Acepta también la dirección "postgresql://..." que da Neon (ver CadenaConexion).
connectionString = CadenaConexion.Normalizar(connectionString);
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// ASP.NET Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.LogoutPath = "/auth/logout";
    options.AccessDeniedPath = "/login";

    // La API (/api/*) la llama la interfaz WebAssembly con fetch: en lugar de redirigir
    // al login (que devolvería HTML), responde 401/403 y el cliente decide qué hacer.
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

// JSON de la API: las entidades tienen referencias circulares (Concepto ↔ ConceptoRubro ↔ Rubro).
// Las fechas viajan en UTC y el navegador no las pasa a su hora local (ver FechaUtcJsonConverter).
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    options.SerializerOptions.Converters.Add(new BlazorApp1_Gtos.Components.Shared.FechaUtcJsonConverter());
});

builder.Services.AddDataProtection()
    .SetApplicationName("SAGF")
    .PersistKeysToDbContext<ApplicationDbContext>();

// Google OAuth — solo se registra si las credenciales estan configuradas
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];

var authBuilder = builder.Services.AddAuthentication();
if (!string.IsNullOrEmpty(googleClientId) && !string.IsNullOrEmpty(googleClientSecret))
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
    });
}

// Servicios de la aplicacion
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<BlazorApp1_Gtos.Services.ConceptoService>();
builder.Services.AddScoped<BlazorApp1_Gtos.Services.RubroService>();
builder.Services.AddScoped<BlazorApp1_Gtos.Services.PresupuestoService>();
builder.Services.AddScoped<BlazorApp1_Gtos.Services.GastoService>();
builder.Services.AddScoped<BlazorApp1_Gtos.Services.UsuarioService>();
builder.Services.AddScoped<BlazorApp1_Gtos.Services.PresupuestoPersonalService>();
builder.Services.AddScoped<BlazorApp1_Gtos.Services.SeguimientoGastoService>();

// Blazor
// Las pantallas interactivas corren en el navegador (proyecto BlazorApp1_Gtos.Client).
// El servidor solo renderiza el layout y las páginas estáticas (login, registro, error)
// y atiende la API. No hay circuitos ni WebSockets.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Crear la base de datos automaticamente al iniciar
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.EnsureCreated();

    // En PostgreSQL, al migrar datos con IDs explicitos (SQLite -> Neon) las
    // secuencias de identidad quedan desalineadas y el primer INSERT falla con
    // "duplicate key". Reparar secuencias en cada arranque (operacion idempotente).
    if (db.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
    {
        // EnsureCreated() no agrega tablas ni columnas a una base que ya existe. SeguimientosGastos
        // y las columnas de deuda de Conceptos se sumaron al modelo después de crear la base de
        // Neon, por eso se crean aquí si faltan (operación idempotente).
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "SeguimientosGastos" (
                "Id" SERIAL PRIMARY KEY,
                "UsuarioId" TEXT NOT NULL,
                "ConceptosSeleccionados" TEXT NOT NULL DEFAULT '',
                "CantidadMeses" INTEGER NOT NULL DEFAULT 6,
                "FechaActualizacion" TIMESTAMP NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS IX_SeguimientosGastos_UsuarioId
                ON "SeguimientosGastos" ("UsuarioId");

            -- Deudas: columnas que se sumaron a Conceptos después de crear la base.
            ALTER TABLE "Conceptos" ADD COLUMN IF NOT EXISTS "EsDeuda" BOOLEAN NOT NULL DEFAULT FALSE;
            ALTER TABLE "Conceptos" ADD COLUMN IF NOT EXISTS "DiaVencimiento" INTEGER NULL;

            -- Claves de Data Protection (ver ApplicationDbContext.DataProtectionKeys)
            CREATE TABLE IF NOT EXISTS "DataProtectionKeys" (
                "Id" SERIAL PRIMARY KEY,
                "FriendlyName" TEXT NULL,
                "Xml" TEXT NULL
            );
            """);

        try
        {
            await db.Database.ExecuteSqlRawAsync("""
                DO $$
                DECLARE
                    r RECORD;
                    maxid BIGINT;
                BEGIN
                    FOR r IN
                        SELECT c.table_name
                        FROM information_schema.columns c
                        WHERE c.table_schema = 'public'
                          AND c.column_name = 'Id'
                          AND c.is_identity = 'YES'
                    LOOP
                        EXECUTE format('SELECT MAX("Id") FROM %I', r.table_name) INTO maxid;
                        IF maxid IS NOT NULL THEN
                            EXECUTE format(
                                'SELECT setval(pg_get_serial_sequence(''public.%I'', ''Id''), %s)',
                                r.table_name, maxid);
                        END IF;
                    END LOOP;
                END $$;
                """);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[Startup] No se pudieron reparar las secuencias: {ex.Message}");
        }
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapControllers();
app.MapApi();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(BlazorApp1_Gtos.Client.Api.ApiBase).Assembly);

app.Run();

