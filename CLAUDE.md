# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

SAGF (Sistema de Administración de Gastos Familiares): app web de presupuesto y gastos familiares. Todo el código, la UI y la documentación están en español; responder al usuario en español latinoamericano. Hay una guía detallada del proyecto (modelo, rutas, servicios, deuda técnica) en `docclaude.md`.

## Comandos

El proyecto .NET está en `BlazorApp1_Gtos/` (subcarpeta del mismo nombre). La solución es `BlazorApp1_Gtos.slnx`.

```bash
cd BlazorApp1_Gtos
dotnet build
dotnet run                      # perfil http: http://localhost:5289
dotnet run --launch-profile https   # https://localhost:7120
docker build -t sagf .          # desde la raíz del repo (Dockerfile expone 8080)
```

- No hay proyecto de tests ni linter configurado.
- No hay migraciones de EF (ver "Base de datos"); `dotnet ef database update` del README no aplica.
- Deploy a Google Cloud Run + Neon: seguir `docs/DEPLOY_Gastos_Cloud.md` (`fly.toml` es un resto de un deploy anterior a Fly.io).
- `wwwroot/lib/` (Bootstrap) está en `.gitignore` pero la app lo necesita; no excluirlo del deploy (`.gcloudignore` lo deja a propósito).

## Arquitectura

**Blazor Web App, Interactive Server, .NET 9**, monolito de una sola capa: páginas Razor → servicios → `ApplicationDbContext` (EF Core 9 + Npgsql). No hay repositorios ni API REST.

- **Páginas** (`Components/Pages/<Módulo>/`): patrón `XxxList.razor` + `XxxForm.razor` (el Form atiende `/nuevo` y `/editar/{Id:int}`). Toda página protegida lleva:
  ```razor
  @attribute [Microsoft.AspNetCore.Authorization.Authorize]
  @rendermode @(new InteractiveServerRenderMode(prerender: false))
  ```
  Los items nuevos de menú van en `Components/Layout/NavMenu.razor`.
- **Servicios** (`Services/`): una clase concreta por módulo, sin interfaces, registrada `AddScoped` en `Program.cs`, que recibe el `DbContext` por constructor. Los reportes de presupuesto (resumen mensual, por rubro, comparativo anual) viven en `PresupuestoService`; el aporte por usuario está en `GastoService`.
- **Gráficos**: Chart.js 4.4.0 por CDN (`App.razor`) + funciones en `window.sagfCharts` (`wwwroot/js/charts.js`), invocadas con `JS.InvokeVoidAsync("sagfCharts.<fn>", ...)` desde `OnAfterRenderAsync`. Cada `<canvas>` va dentro de un `<div class="ui-grafico">` (alto fijo; `maintainAspectRatio` está desactivado globalmente).
- **Interfaz**: hay un sistema visual común. Los tokens (colores, radios, fuente Public Sans) y las clases `ui-*` están en `wwwroot/app.css`; los íconos son Bootstrap Icons por CDN (`<i class="bi bi-...">`). Toda página nueva usa `<div class="ui-pagina">` + `<EncabezadoPagina>`, y, según corresponda, `<SelectorPeriodo>` (mes o año), `<EstadoVacio>`, `<BarraUso>` y `<Etiqueta>` (en `Components/Shared`). Las tablas van con `class="ui-tabla"` dentro de `ui-panel sin-relleno`; las acciones de fila son `ui-accion`. Montos, meses y fechas se formatean con `Formato` (`Components/Shared/Formato.cs`), nunca con `ToString("C")`. Los estilos propios de una pantalla van en su `.razor.css`.
- **Autenticación**: el login/logout NO ocurre en Blazor sino en `Controllers/AuthController.cs` (MVC, rutas `/auth/*`), porque la cookie de Identity necesita una respuesta HTTP real. `Login.razor` hace un POST de formulario a `/auth/login`. Google OAuth solo se registra si `Authentication:Google:ClientId/ClientSecret` tienen valor. `EmailsAutorizados` en `appsettings.json` es una lista blanca (si está vacía, entra cualquiera). No hay roles, y el login no revisa `ApplicationUser.Activo`.

### Modelo de dominio (lo que no es obvio)

- Conceptos, Rubros, Presupuestos y Gastos son **compartidos por todos los usuarios** (datos familiares). Solo `PresupuestoPersonal` y `SeguimientoGasto` son por usuario: sus servicios sacan el `UsuarioId` del claim `NameIdentifier` vía `IHttpContextAccessor` y filtran todas las consultas por él. Para datos privados nuevos, seguir ese patrón.
- `Gasto` representa **tanto ingresos como egresos**; el tipo sale de `Concepto.Tipo` (`TipoConcepto.Ingreso/Egreso`).
- `PresupuestoMensual` es único por (`Anio`, `Mes`). Cada `Gasto` debe colgar de un presupuesto: `GastoForm` busca el presupuesto del mes de la **fecha** del gasto y no guarda si ese presupuesto no existe.
- `Concepto` ↔ `Rubro` es N a N (`ConceptoRubro`). En el resumen por rubro, un concepto suma en cada rubro activo que tenga; si no tiene ninguno, va a "SIN RUBRO".
- Conceptos, rubros y usuarios no se borran: se activan o desactivan (`ToggleActivoAsync`).

## Base de datos

- PostgreSQL (Neon en producción). Connection string: `ConnectionStrings:DefaultConnection`. Si está vacía, `Program.cs` usa `Host=localhost;Database=sagf;Username=postgres;Password=postgres`. En Cloud Run llega por la variable de entorno `ConnectionStrings__DefaultConnection`. Los secretos van en `appsettings.Development.json` (ignorado por git) o en variables de entorno, nunca en `appsettings.json`.
- **El esquema se crea con `EnsureCreated()`, sin migraciones.** Si cambiás el modelo (`Models/` o `ApplicationDbContext.OnModelCreating`), una base existente **no se actualiza**: hay que aplicar el `ALTER TABLE`/`CREATE TABLE` a mano en Neon (y en la base local) o proponer al usuario adoptar migraciones de EF.
- En cada arranque, `Program.cs` realinea las secuencias de identidad de Postgres (necesario porque los datos vinieron de SQLite con IDs explícitos, vía `migrar_a_neon.py`).
- `Npgsql.EnableLegacyTimestampBehavior` está activado. Al guardar fechas de inputs, el código usa `DateTime.SpecifyKind(fecha, DateTimeKind.Utc)`; mantener ese patrón para evitar `DbUpdateException`.
- Al arrancar, `Program.cs` también crea la tabla `SeguimientosGastos` si falta (`CREATE TABLE IF NOT EXISTS`), porque se agregó al modelo después de crear la base de Neon. Es el patrón a seguir si se agrega otra tabla sin adoptar migraciones.
- Para formatear meses y montos se usa la cultura `es-AR`.

## Convenciones del equipo (de `.github/agents/Programacion.agent.md`)

- Código simple y legible (KISS), con comentarios que expliquen la intención donde la lógica no sea obvia.
- No introducir patrones de arquitectura complejos (Repository, CQRS, Clean Architecture, DDD) sin proponerlo antes y tener la confirmación del usuario.
- Priorizar las librerías nativas de .NET. Antes de agregar un paquete NuGet de terceros, pedir permiso e indicar su licencia (libre o paga).

## Documentación funcional

Los casos de uso están en `docs/CASOS_DE_USO.md` (CU-01 a CU-25) y las mejoras pendientes en `docs/MejorasCU.md`. Las especificaciones, el modelo de datos, los casos de prueba y la planificación están en `Documentacion/01..06-*.md`.
**Antes de leer código, consultar `docclaude.md`**: tiene el catálogo de pantallas (ruta, qué hace, qué métodos de servicio usa, parámetros de URL), los DTOs, el sistema visual (tokens, componentes compartidos con sus parámetros, clases `ui-*`, funciones de `charts.js`), plantillas de listado y formulario, reglas de negocio y deuda técnica. Al cambiar pantallas, servicios o estilos, actualizar la sección correspondiente de `docclaude.md`.
