# DEPLOY Gastos Cloud — Detalle del Proyecto SAGF

**Proyecto:** SAGF — Sistema de Administración de Gastos Familiares
**Fecha del documento:** 2026-08-03
**Repositorio:** `C:\Proyectos NET\GastosCT\BlazorApp1_Gtos`
**Entorno de producción:** Google Cloud Run + Neon PostgreSQL

---

## 1. Resumen del Proyecto

SAGF es una aplicación web para la administración de presupuestos y gastos familiares. Permite a cada usuario llevar el control de sus ingresos y egresos mensuales, organizados por rubros y conceptos.

### Funcionalidades principales

- CRUD de **Rubros** (categorías de gastos/ingresos)
- CRUD de **Conceptos** (tipos de ingreso/egreso, asignados a rubros)
- CRUD de **Presupuestos Mensuales** (presupuesto por período, con arrastre del mes anterior)
- CRUD de **Gastos** (registro de movimientos, con indicador de presupuesto/ejecución)
- **Presupuesto Personal** (objetivos de ahorro por usuario, con copia del mes anterior)
- **Reportes**: resumen mensual, comparativo anual, detalle por concepto, resumen por rubro, gráficos (Chart.js)
- **Autenticación** con Google OAuth + ASP.NET Identity
- **Multi-usuario** con listado de usuarios y activación/desactivación

---

## 2. Stack Tecnológico

| Capa | Tecnología |
|---|---|
| Frontend / Backend | Blazor Interactive Server (.NET 9) |
| Base de datos | PostgreSQL 16 (Neon, serverless) |
| ORM | Entity Framework Core 9 + Npgsql |
| Autenticación | ASP.NET Identity + Google OAuth |
| Hosting | Google Cloud Run (contenedor Docker) |
| Repositorio de imágenes | Google Artifact Registry |

### Paquetes NuGet principales (BlazorApp1_Gtos.csproj)

- `Microsoft.AspNetCore.Authentication.Google` 9.0.0
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 9.0.0
- `Microsoft.EntityFrameworkCore.Design` 9.0.0
- `Microsoft.EntityFrameworkCore.Tools` 9.0.0
- `Npgsql.EntityFrameworkCore.PostgreSQL` 9.0.4

> Nota: las migraciones EF fueron eliminadas del repo; la base se crea/sincroniza con `EnsureCreated()` al arrancar la app.

---

## 3. Arquitectura del Proyecto

```
BlazorApp1_Gtos/                      # Raíz del repositorio
├── BlazorApp1_Gtos/                  # Proyecto principal (ASP.NET Core)
│   ├── Components/
│   │   ├── Layout/                   # MainLayout, NavMenu, ReconnectModal
│   │   ├── Pages/                    # Páginas por módulo (ver sección 4)
│   │   └── Shared/                   # InputDecimal, RedirectToLogin
│   ├── Controllers/                  # AuthController.cs
│   ├── Data/                         # ApplicationDbContext.cs
│   ├── Models/                       # Entidades y DTOs
│   ├── Services/                     # Lógica de negocio (6 servicios)
│   ├── wwwroot/                      # Estáticos (CSS, JS, lib/)
│   ├── Program.cs                    # Entry point + configuración
│   └── appsettings.json              # Configuración base
├── Dockerfile                        # Imagen del contenedor
├── docs/                             # Documentación (este documento)
└── .ai/                              # Memoria persistente de contexto IA
```

### Módulos (Components/Pages)

| Módulo | Páginas |
|---|---|
| Conceptos | ConceptoList, ConceptoForm |
| Rubros | RubroList, RubroForm, RubroConceptos |
| Presupuestos | PresupuestoList, PresupuestoForm (con "Arrastrar del mes anterior") |
| Gastos | GastoList, GastoForm |
| Presupuesto Personal | PresupuestoPersonalList, PresupuestoPersonalForm |
| Reportes | ResumenMensual, ComparativoAnual, DetalleConcepto, ResumenRubros, DonaEgresosRubros, AporteUsuario |
| Usuarios | UsuarioList |
| Auth | Login, Registro |

### Servicios (Services/)

| Servicio | Propósito |
|---|---|
| `RubroService` | CRUD de rubros + asignación de conceptos |
| `ConceptoService` | CRUD de conceptos + asignación masiva a rubros |
| `PresupuestoService` | CRUD de presupuestos + reportes (resumen, comparativo, por rubro) |
| `GastoService` | CRUD de gastos + consultas por período |
| `UsuarioService` | Listado de usuarios + activar/desactivar |
| `PresupuestoPersonalService` | CRUD de presupuesto personal + copia del mes anterior |

### Modelos de datos (Models/)

Entidades: `Rubro`, `Concepto`, `ConceptoRubro`, `Gasto`, `PresupuestoMensual`, `PresupuestoMensualDetalle`, `PresupuestoPersonal`, `ApplicationUser`.
DTOs de reportes: `ResumenConceptoDto`, `ResumenRubroDto`, `ComparativoMesDto`, `AporteUsuarioDto`, `ConceptoAsignacionRubroDto`.

---

## 4. Base de Datos — Neon PostgreSQL

### 4.1. Proveedor

Neon es una base de datos PostgreSQL **serverless** con tier gratuito permanente (0.5 GB). Se usa en producción porque SQLite **no funciona** en Cloud Run (el filesystem es efímero y los datos se perderían al reiniciar el contenedor).

### 4.2. Conexión

La connection string se define por **variable de entorno** en Cloud Run (`ConnectionStrings__DefaultConnection`), formato Npgsql:

```
Host=<host>.neon.tech;Database=<db>;Username=<usuario>;Password=<password>;SSL Mode=Require;
```

- Neon exige TLS/SSL → la connection string incluye `SSL Mode=Require;` (Npgsql lo soporta nativamente).
- El valor real (con password) **no se guarda en el código** ni en este documento; se inyecta como secreto en Cloud Run.

### 4.3. Tablas

La app usa `EnsureCreated()` en `Program.cs` al arrancar, que crea automáticamente el esquema si no existe (no requiere migraciones manuales).

| Tabla | Contenido |
|---|---|
| `AspNetUsers`, `AspNetRoles`, `AspNetUserClaims`, `AspNetUserRoles`, `AspNetUserLogins`, `AspNetUserTokens` | ASP.NET Identity |
| `Rubros` | Categorías de conceptos |
| `Conceptos` | Tipos de ingreso/egreso (enum `TipoConcepto`) |
| `ConceptoRubros` | Relación N:N concepto ↔ rubro (PK compuesta) |
| `PresupuestosMensuales` | Presupuesto mensual (índice único `Anio, Mes`) |
| `PresupuestosMensualesDetalle` | Detalle por concepto (índice único `PresupuestoMensualId, ConceptoId`) |
| `Gastos` | Movimientos de gasto/ingreso |
| `PresupuestosPersonales` | Presupuesto personal por usuario |

### 4.4. Migración desde SQLite (histórica)

Los datos originales vivían en `sagf.db` (SQLite). Se migraron una única vez a Neon mediante el script `migrar_a_neon.py` (psycopg2), que:

1. Trunca las tablas existentes en Neon.
2. Inserta los datos respetando el orden de FKs (padres antes que hijos).
3. Convierte tipos SQLite → PostgreSQL (REAL → NUMERIC, TEXT → TIMESTAMP, INTEGER → BOOLEAN).
4. Sincroniza las secuencias de identidad (`setval`).

> ⚠️ Si la migración no actualiza las secuencias, el primer `INSERT` falla con `23505 duplicate key`. Ver sección 6.

---

## 5. Deploy — Google Cloud Run

### 5.1. Configuración actual (producción)

| Ítem | Valor |
|---|---|
| Proyecto GCP | `sagf-prod` |
| Servicio Cloud Run | `sagf` |
| Región | `us-central1` |
| URL pública | `https://sagf-574978711977.us-central1.run.app` |
| Repositorio de imágenes | `us-central1-docker.pkg.dev/sagf-prod/sagf-repo` |
| Imagen | `us-central1-docker.pkg.dev/sagf-prod/sagf-repo/sagf:latest` |
| Última revisión desplegada | `sagf-00013-dft` (100% del tráfico) |
| Memoria | 512Mi |
| Instancias | min 0 / max 2 |

### 5.2. Dockerfile

El `Dockerfile` está en la raíz del repositorio (`BlazorApp1_Gtos/Dockerfile`). Construye la imagen con .NET SDK 9.0 y publica en Release; el runtime escucha en el puerto 8080.

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ./BlazorApp1_Gtos/BlazorApp1_Gtos.csproj .
RUN dotnet restore
COPY ./BlazorApp1_Gtos/ .
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "BlazorApp1_Gtos.dll"]
```

> El `COPY ./BlazorApp1_Gtos/ .` copia el código del working tree local, por lo que la imagen siempre incluye los cambios no commiteados.

### 5.3. Variables de entorno del servicio

| Variable | Descripción |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | Connection string de Neon (contiene la password) |
| `EmailsAutorizados__0` / `__1` | Emails permitidos para registrarse |
| `Authentication__Google__ClientId` | Client ID de Google OAuth |
| `Authentication__Google__ClientSecret` | Secret de Google OAuth |

> En Cloud Run, los `__` dobles equivalen a `:` en la configuración .NET (ej. `ConnectionStrings__DefaultConnection` → `ConnectionStrings:DefaultConnection`).

### 5.4. Pasos para actualizar el deploy

Desde la **raíz del repositorio** (`C:\Proyectos NET\GastosCT\BlazorApp1_Gtos`):

```bash
# 1. Construir la imagen localmente
docker build -t us-central1-docker.pkg.dev/sagf-prod/sagf-repo/sagf:latest .

# 2. Subir la imagen a Artifact Registry (previa auth)
gcloud auth configure-docker us-central1-docker.pkg.dev
docker push us-central1-docker.pkg.dev/sagf-prod/sagf-repo/sagf:latest

# 3. Desplegar en Cloud Run (conserva las variables de entorno existentes)
gcloud run deploy sagf \
    --image=us-central1-docker.pkg.dev/sagf-prod/sagf-repo/sagf:latest \
    --region=us-central1 \
    --platform=managed
```

> Al finalizar, Cloud Run crea una nueva revisión y enruta el 100% del tráfico. Las variables de entorno se mantienen salvo que se indiquen con `--set-env-vars`.

### 5.5. Google OAuth

En Google Cloud Console → Credenciales, el Client ID OAuth debe tener registrada la URI de redirección de producción:

```
https://sagf-574978711977.us-central1.run.app/auth/google-callback
```

Los cambios en Google Cloud Console pueden tardar hasta 5 minutos en propagarse.

---

## 6. Solución de Problemas

### 6.1. "An unhandled error has occurred. Reload" al guardar presupuesto (FIX aplicado)

**Síntoma:** al arrastrar el presupuesto del mes anterior y guardarlo en producción, la app mostraba el error genérico de Blazor y no guardaba.

**Causa raíz:** tras la migración de datos SQLite → Neon, las **secuencias de identidad** de PostgreSQL quedaron desalineadas con los IDs migrados (se insertaron con IDs explícitos y las secuencias nunca avanzaron). El primer `INSERT` intentaba usar un ID ya existente:

```
Npgsql.PostgresException: 23505: duplicate key value violates unique constraint "PK_PresupuestosMensuales"
```

**Fix (en `Program.cs`):** después de `EnsureCreated()`, y solo con el proveedor PostgreSQL, se ejecuta un bloque SQL idempotente que sincroniza `setval(pg_get_serial_sequence(...), MAX(Id))` en **todas** las tablas con columna `Id` identity. Corre en cada arranque, por lo que la reparación es automática al redeployar.

**Fix auxiliar (en `PresupuestoForm.razor`):** `Guardar()` captura excepciones y muestra el mensaje real en pantalla (además de loguearlo), en lugar del mensaje genérico de Blazor.

### 6.2. Ver logs de Cloud Run

```bash
# Logs del servicio (últimos)
gcloud logging read "resource.type=cloud_run_revision AND resource.labels.service_name=sagf" --limit=50

# Logs en tiempo real
gcloud beta run logs tail sagf --region=us-central1
```

O desde la consola: **Cloud Run → sagf → Logs**.

### 6.3. Errores comunes

| Error | Causa / Solución |
|---|---|
| `23505 duplicate key ... PK_*` | Secuencias desalineadas. Solucionado con el fix de arranque (sección 6.1). Si persiste, ejecutar a mano el `setval` en el SQL Editor de Neon. |
| `redirect_uri_mismatch` en login Google | La URI de callback no está registrada (ver sección 5.5). |
| Login no funciona / app no arranca | Verificar las variables de entorno y la connection string de Neon en Cloud Run. |
| `Reconnecting...` en Blazor | WebSockets bloqueados. Cloud Run los soporta; verificar que no haya proxy intermedio que los bloquee. |

---

## 7. Comandos Útiles

```bash
# Ver estado del servicio
gcloud run services describe sagf --region=us-central1

# Ver las variables de entorno actuales
gcloud run services describe sagf --region=us-central1 --format="yaml(spec.template.spec.containers[0].env)"

# Redesplegar con una imagen ya subida
gcloud run deploy sagf --image=<imagen> --region=us-central1

# Inspeccionar la imagen en Artifact Registry
gcloud container images list --repository=us-central1-docker.pkg.dev/sagf-prod/sagf-repo
```

---

## 8. Notas Finales

- El entorno local de desarrollo usa SQLite; el entorno de producción usa Neon PostgreSQL. La elección del proveedor se hace automáticamente por la connection string (si contiene `Host=` → PostgreSQL).
- La base de datos se crea con `EnsureCreated()` en cada arranque; no hay migraciones EF en el repo.
- No commitear secretos: la password de Neon y el secret de Google OAuth viven solo en las variables de entorno de Cloud Run.
