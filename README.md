# SAGF — Sistema de Administración de Gastos Familiares

Aplicación web para planificar el presupuesto mensual de la familia, cargar ingresos y egresos y ver reportes de previsto contra real.

**Stack:** Blazor Web App (Interactive Server, .NET 9) · EF Core 9 · PostgreSQL (Neon) · ASP.NET Identity + Google OAuth · Chart.js · Google Cloud Run.

> Guía completa para entender y modificar la app sin leer el código: **[docclaude.md](docclaude.md)** (modelo de datos, servicios, catálogo de pantallas, sistema visual, reglas de negocio, deuda técnica).

---

## Requisitos

- .NET 9 SDK
- Una base PostgreSQL: local (`Host=localhost;Database=sagf;Username=postgres;Password=postgres`) o Neon.
- Navegador moderno. La app carga Chart.js, la fuente Public Sans y Bootstrap Icons desde internet.

## Configurar la base

Crear `BlazorApp1_Gtos/appsettings.Development.json` (está ignorado por git):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=...;Port=5432;Database=...;Username=...;Password=...;SSL Mode=Require;"
  }
}
```

Usá el formato `clave=valor`. La cadena `postgresql://...` que muestra Neon no funciona tal cual: hay que convertirla.

La primera vez la app crea las tablas sola (`EnsureCreated`). No hay migraciones de EF.

## Ejecutar

```bash
cd BlazorApp1_Gtos          # carpeta del proyecto .NET
dotnet run --launch-profile https
```

Abrí https://localhost:7120 (o http://localhost:5289 con `dotnet run`).

También podés usar los scripts de esta carpeta:

| Script | Uso |
|---|---|
| `INICIAR.bat` | Inicia la app y abre el navegador. |
| `SAGF.bat` | Menú: iniciar, setup completo la primera vez, compilar, limpiar, certificado HTTPS. |
| `run.bat` | `dotnet run`, o `build` / `clean` / `restore`. |
| `ConfigurarHTTPS.bat` | Confía el certificado de desarrollo (ejecutar como administrador). |

## Problemas comunes

| Síntoma | Solución |
|---|---|
| "La conexión no es privada" | `dotnet dev-certs https --trust` (o `ConfigurarHTTPS.bat` como administrador). |
| `Failed to connect to 127.0.0.1:5432` | No hay PostgreSQL local corriendo: inicialo o configurá Neon en `appsettings.Development.json`. |
| "El archivo se ha bloqueado por: BlazorApp1_Gtos" al compilar | Ya hay una instancia corriendo: detenela con `Ctrl+C` o `Get-Process BlazorApp1_Gtos \| Stop-Process`. |
| `'.\sagf.bat' no se reconoce` | Los `.bat` están en esta carpeta, no en la del proyecto: `..\SAGF.bat`. |
| Advertencias `RZ10012` al compilar | Son conocidas y no afectan el funcionamiento. |

## Deploy

Google Cloud Run + Neon: ver [docs/DEPLOY_Gastos_Cloud.md](docs/DEPLOY_Gastos_Cloud.md). Los secretos (connection string, Google OAuth) van como variables de entorno del servicio, nunca en `appsettings.json`.

## Documentación

| Archivo | Para qué |
|---|---|
| [docclaude.md](docclaude.md) | Guía técnica completa (empezar por acá). |
| [CLAUDE.md](CLAUDE.md) | Reglas cortas para agentes de IA. |
| [docs/CASOS_DE_USO.md](docs/CASOS_DE_USO.md) | Casos de uso CU-01 a CU-25. |
| [docs/MejorasCU.md](docs/MejorasCU.md) | Mejoras pendientes. |
| [Documentacion/](Documentacion/) | Especificaciones, modelo de datos, casos de prueba y planificación. |
