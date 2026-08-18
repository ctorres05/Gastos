# Programación Previa al Deploy — SAGF

**Objetivo:** Dejar el proyecto listo para ser desplegado en Fly.io + Neon (PostgreSQL).  
**Referencia:** Ver `docs/GUIA_DEPLOY_v2_FlyIO.md` para los pasos de deploy una vez completadas estas tareas.  
**Estado general:** 🔴 Pendiente

---

## Lista de tareas

| # | Tarea | Archivos afectados | Depende de | Estado |
|---|---|---|---|---|
| 1 | Limpiar `appsettings.json` | `appsettings.json` | — | ⬜ Pendiente |
| 2 | Migrar SQLite → PostgreSQL | `.csproj`, `Program.cs` | — | ⬜ Pendiente |
| 3 | Regenerar migraciones para PostgreSQL | `Migrations/` | Tarea 2 + cuenta Neon | ⬜ Pendiente |
| 4 | Crear `Dockerfile` | `Dockerfile` (nuevo) | — | ⬜ Pendiente |
| 5 | Verificar build local con Docker | — | Tareas 2, 3, 4 | ⬜ Pendiente |

---

## Tarea 1 — Limpiar `appsettings.json`

**Tiempo estimado:** 5 minutos  
**Tipo:** Seguridad — obligatorio antes de subir el código a GitHub  
**Archivo:** `BlazorApp1_Gtos/appsettings.json`

### Problema actual
El archivo contiene las credenciales reales de Google OAuth (`ClientId` y `ClientSecret`) en texto plano. Si este archivo se sube a un repositorio público o privado compartido, las credenciales quedan expuestas.

### Qué hacer
Reemplazar los valores reales por cadenas vacías. Los valores reales se configuran como variables de entorno directamente en Fly.io (ver GUIA_DEPLOY_v2_FlyIO.md, Paso 4.5).

### Resultado esperado
```json
{
  "ConnectionStrings": {
    "DefaultConnection": ""
  },
  "Authentication": {
    "Google": {
      "ClientId": "",
      "ClientSecret": ""
    }
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "EmailsAutorizados": [
    "carlos.ctorres@gmail.com",
    "maguicordoba@gmail.com"
  ]
}
```

> Los valores reales de Google OAuth se guardan como secretos en Fly.io, nunca en el código.

---

## Tarea 2 — Migrar SQLite → PostgreSQL

**Tiempo estimado:** 10 minutos  
**Tipo:** Técnico — bloqueante para el deploy  
**Archivos:** `BlazorApp1_Gtos/BlazorApp1_Gtos.csproj`, `BlazorApp1_Gtos/Program.cs`

### Problema actual
El proyecto usa SQLite como base de datos. En cualquier plataforma cloud (Fly.io, Railway, Azure), el sistema de archivos es efímero: al reiniciar el contenedor, el archivo `sagf.db` se borra y se pierden todos los datos.

### Paso 2.1 — Agregar paquete NuGet de PostgreSQL

Ejecutar desde la carpeta `BlazorApp1_Gtos/BlazorApp1_Gtos`:
```powershell
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 9.0.4
```

### Paso 2.2 — Quitar paquete de SQLite

```powershell
dotnet remove package Microsoft.EntityFrameworkCore.Sqlite
```

### Paso 2.3 — Modificar `Program.cs`

Reemplazar en `Program.cs`:
```csharp
// ELIMINAR:
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// AGREGAR:
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
```

### Resultado esperado en `.csproj`
- ✅ Paquete `Npgsql.EntityFrameworkCore.PostgreSQL` presente
- ❌ Paquete `Microsoft.EntityFrameworkCore.Sqlite` eliminado

### Resultado esperado en `Program.cs`
- ✅ `UseNpgsql(...)` en lugar de `UseSqlite(...)`

---

## Tarea 3 — Regenerar las migraciones para PostgreSQL

**Tiempo estimado:** 10 minutos  
**Tipo:** Técnico — bloqueante para el deploy  
**Archivos:** Toda la carpeta `BlazorApp1_Gtos/Migrations/`  
**Depende de:** Tarea 2 completada + cuenta creada en Neon (neon.tech)

### Problema actual
Las 2 migraciones existentes (`20260601185806_InitialCreate` y `20260604224329_AddRubrosYConceptoRubros`) fueron generadas para SQLite. Contienen sintaxis y tipos de datos incompatibles con PostgreSQL. Si se usan tal cual, la aplicación fallará al iniciar en producción.

### Pre-requisito externo — Crear cuenta en Neon

Antes de ejecutar este paso necesitás:
1. Ir a **https://neon.tech** → registrarse con GitHub o Google (gratis)
2. Crear un proyecto: nombre `sagf-prod`, región `AWS us-east-2`, PostgreSQL 16
3. Ir a **"Connection Details"** y copiar la cadena de conexión en formato Npgsql:
   ```
   Host=ep-XXXX.us-east-2.aws.neon.tech;Database=neondb;Username=neondb_owner;Password=XXXX;SSL Mode=Require;
   ```
4. Guardar esa cadena — se usa en este paso y en Fly.io

### Paso 3.1 — Eliminar migraciones actuales

```powershell
cd "C:\Proyectos NET\GastosCT\BlazorApp1_Gtos"
Remove-Item -Recurse -Force BlazorApp1_Gtos\Migrations
```

### Paso 3.2 — Generar nueva migración para PostgreSQL

```powershell
# Establecer la connection string de Neon como variable de entorno temporal
$env:ConnectionStrings__DefaultConnection = "Host=ep-XXXX.us-east-2.aws.neon.tech;Database=neondb;Username=neondb_owner;Password=XXXX;SSL Mode=Require;"

# Generar la migración
& "C:\Program Files\dotnet\dotnet.exe" ef migrations add InitialCreate `
  --project BlazorApp1_Gtos `
  --startup-project BlazorApp1_Gtos
```

### Resultado esperado
- ❌ Carpeta `Migrations/` anterior eliminada
- ✅ Nueva carpeta `Migrations/` con un único archivo `[fecha]_InitialCreate.cs` con sintaxis PostgreSQL

---

## Tarea 4 — Crear el `Dockerfile`

**Tiempo estimado:** 5 minutos  
**Tipo:** Técnico — requerido por Fly.io  
**Archivo:** `Dockerfile` (nuevo, en la raíz del repositorio junto a `BlazorApp1_Gtos.slnx`)

### Problema actual
No existe ningún `Dockerfile` en el proyecto. Fly.io necesita uno para saber cómo compilar y ejecutar la aplicación.

### Contenido del Dockerfile a crear

Crear el archivo `Dockerfile` en `C:\Proyectos NET\GastosCT\BlazorApp1_Gtos\Dockerfile`:

```dockerfile
# Etapa 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copiar y restaurar dependencias
COPY BlazorApp1_Gtos/BlazorApp1_Gtos.csproj BlazorApp1_Gtos/
RUN dotnet restore BlazorApp1_Gtos/BlazorApp1_Gtos.csproj

# Copiar todo el código fuente
COPY BlazorApp1_Gtos/ BlazorApp1_Gtos/

# Compilar y publicar
WORKDIR /src/BlazorApp1_Gtos
RUN dotnet publish BlazorApp1_Gtos.csproj \
    --configuration Release \
    --output /app/publish \
    /p:UseAppHost=false

# Etapa 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "BlazorApp1_Gtos.dll"]
```

### Resultado esperado
- ✅ Archivo `Dockerfile` presente en la raíz del repositorio
- ✅ El build multi-stage reduce el tamaño de la imagen final (solo runtime, sin SDK)

---

## Tarea 5 — Verificar build local con Docker

**Tiempo estimado:** 5-10 minutos (la primera vez descarga las imágenes base ~1 GB)  
**Tipo:** Validación — confirma que todo lo anterior funciona antes de subir a la nube  
**Depende de:** Tareas 2, 3 y 4 completadas  
**Requisito:** Docker Desktop instalado y corriendo

### Comandos

```powershell
cd "C:\Proyectos NET\GastosCT\BlazorApp1_Gtos"

# Construir la imagen
docker build -t sagf-local .
```

### Resultado esperado
```
...
Successfully built XXXXXXXX
Successfully tagged sagf-local:latest
```

Si el comando termina sin errores, el proyecto está listo para el deploy en Fly.io.

### Si hay errores
| Error | Causa probable | Solución |
|---|---|---|
| `Cannot find package Npgsql...` | Tarea 2 incompleta | Verificar que el paquete Npgsql está en el `.csproj` |
| `UseNpgsql not found` | `Program.cs` no fue modificado | Verificar Tarea 2, Paso 2.3 |
| `No migrations found` | Tarea 3 incompleta | Regenerar migraciones |
| `COPY failed: file not found` | Ruta en Dockerfile incorrecta | Verificar que el Dockerfile está en la raíz del repositorio |

---

## Checklist final antes del deploy

Una vez completadas las 5 tareas, verificar:

- [ ] `appsettings.json` no contiene credenciales reales
- [ ] `Program.cs` usa `UseNpgsql` (no `UseSqlite`)
- [ ] `.csproj` contiene `Npgsql.EntityFrameworkCore.PostgreSQL` y NO contiene `Sqlite`
- [ ] Carpeta `Migrations/` contiene solo una migración nueva (para PostgreSQL)
- [ ] `Dockerfile` existe en la raíz del repositorio
- [ ] `docker build -t sagf-local .` termina sin errores

✅ Con todos estos puntos marcados, continuar con `docs/GUIA_DEPLOY_v2_FlyIO.md` desde el **Paso 4**.
