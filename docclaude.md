# docclaude.md — Guía del proyecto SAGF para hacer modificaciones

> **SAGF – Sistema de Administración de Gastos Familiares**
> Actualizado el 02/12/2026, después de migrar la interfaz a Blazor WebAssembly.
> Objetivo: que cualquier persona (o agente de IA) pueda entender cómo está armada la app y **dónde tocar para hacer cambios sin tener que leer el código**. Si algo de este documento deja de coincidir con el código, el código manda: corregí el documento.

---

## 1. Resumen

SAGF es una aplicación web para administrar el presupuesto familiar. Con ella se puede:

- Definir **Conceptos** de ingreso o egreso (ej. "Sueldo", "Luz", "Supermercado") y agruparlos en **Rubros** (ej. "Servicios", "Hogar").
- Armar un **Presupuesto Mensual** (uno por año/mes) con el importe previsto para cada concepto.
- Cargar **Gastos** (movimientos reales, sean ingresos o egresos) asociados a un concepto y al presupuesto del mes.
- Ver **reportes**: previsto contra real por mes, por rubro, por concepto, por usuario y comparación anual, con gráficos Chart.js.
- Llevar un **Presupuesto Personal** por usuario (objetivos con monto objetivo y monto acumulado).
- Configurar un **Seguimiento de Gastos** (CU-25): elegir conceptos y ver su evolución en los últimos 3, 6 o 12 meses.

Es **multiusuario y familiar**: conceptos, rubros, presupuestos y gastos son **compartidos** por todos. Solo el Presupuesto Personal y la configuración de Seguimiento son **propios de cada usuario**.

---

## 2. Stack tecnológico

| Capa | Tecnología |
|---|---|
| Interfaz | **Blazor WebAssembly** (.NET 9): las pantallas corren en el navegador (proyecto `BlazorApp1_Gtos.Client`) |
| Backend | ASP.NET Core 9 (proyecto `BlazorApp1_Gtos`): sirve la interfaz, el layout y las páginas estáticas, y una **API** `/api/*` (minimal API) sobre los servicios |
| ORM | Entity Framework Core 9 |
| Base de datos | **PostgreSQL** vía `Npgsql.EntityFrameworkCore.PostgreSQL` 9.0.4 (Neon en producción; local o Neon en desarrollo) |
| Autenticación | ASP.NET Core Identity (email y contraseña) + Google OAuth (opcional) |
| Estilos | Bootstrap 5 (en `wwwroot/lib`, ignorado por git) + sistema visual propio en `wwwroot/app.css` (clases `ui-*`) + CSS aislado por pantalla (`.razor.css`) |
| Tipografía e íconos | **Public Sans** (Google Fonts) y **Bootstrap Icons 1.11.3** (jsDelivr), ambos por CDN en `Components/App.razor` |
| Gráficos | Chart.js 4.4.0 por CDN + `wwwroot/js/charts.js` (interop JS) |
| Contenedor | `Dockerfile` (SDK 9 → runtime aspnet 9, puerto 8080) |
| Hosting | Google Cloud Run (ver `docs/DEPLOY_Gastos_Cloud.md`); `fly.toml` es un resto del deploy anterior a Fly.io |

> Históricamente la app usaba **SQLite** (`sagf.db`). Se migró a Postgres/Neon con `migrar_a_neon.py` (script de una sola vez, se conserva como referencia). El código y los archivos de SQLite se eliminaron el 17/11/2026.

---

## 3. Estructura de carpetas

```
BlazorApp1_Gtos/                    ← raíz del repo de la app (este archivo)
├── BlazorApp1_Gtos.slnx            ← solución
├── CLAUDE.md                       ← instrucciones cortas para agentes de IA
├── Dockerfile, fly.toml, .gcloudignore, .dockerignore
├── migrar_a_neon.py                ← migración única SQLite → Neon
├── *.bat                           ← scripts de arranque locales (ver sección 9)
├── docs/                           ← casos de uso, deploy, mejoras, migración a Neon
├── Documentacion/                  ← especificaciones, modelo de datos, CU, casos de prueba, planificación
├── .github/agents/                 ← prompts de agentes (Copilot)
└── BlazorApp1_Gtos/                ← proyecto .NET
    ├── Program.cs                  ← configuración, DI, auth, creación de BD
    ├── appsettings.json            ← config (credenciales vacías; se inyectan por env vars)
    ├── appsettings.Development.json← connection string de la base local (ignorado por git)
    ├── Api/ApiEndpoints.cs         ← API /api/* que usa la interfaz (ver sección 5.1)
    ├── Controllers/AuthController.cs  ← login/logout/registro/Google (MVC, fuera de Blazor)
    ├── Data/ApplicationDbContext.cs   ← DbContext + configuración del modelo
    ├── Models/ApplicationUser.cs   ← usuario de Identity (no viaja al navegador)
    ├── Services/                   ← lógica de negocio (una clase por módulo)
    ├── Components/
    │   ├── App.razor               ← <head>: fuentes, íconos, Bootstrap, app.css, Chart.js
    │   ├── Routes.razor, _Imports.razor
    │   ├── Layout/                 ← MainLayout (barra lateral + superior), EmptyLayout (login), NavMenu
    │   └── Pages/                  ← solo páginas estáticas: Login, Registro, Error, NotFound
    └── wwwroot/
        ├── app.css                 ← sistema visual (tokens, tema de Bootstrap, clases ui-*)
        ├── js/charts.js            ← funciones de gráficos (window.sagfCharts)
        └── lib/                    ← Bootstrap (ignorado por git, pero necesario: ver .gcloudignore)
BlazorApp1_Gtos.Client/             ← interfaz WebAssembly (corre en el navegador)
    ├── Program.cs                  ← HttpClient + registro de los clientes de la API
    ├── Api/ApiBase.cs, Clientes.cs ← ConceptoApi, GastoApi, ... (mismos métodos que los servicios)
    └── Components/
        ├── Pages/                  ← una carpeta por módulo (List + Form), cada una con su .razor.css si lo necesita
        └── Shared/                 ← componentes reutilizables (ver sección 7)
BlazorApp1_Gtos.Shared/             ← lo que usan servidor y cliente
    ├── Models/                     ← entidades, DTOs de reportes, UsuarioDto, cuerpos de la API
    └── Formato.cs                  ← formatos de montos, meses y fechas
```

Referencias: servidor → Client → Shared. El servidor renderiza el layout (barra lateral y superior) y cada pantalla interactiva se monta como componente WebAssembly dentro de él. No hay circuitos ni WebSockets.

---

## 4. Modelo de datos

```mermaid
erDiagram
    Rubro ||--o{ ConceptoRubro : agrupa
    Concepto ||--o{ ConceptoRubro : pertenece
    PresupuestoMensual ||--o{ PresupuestoMensualDetalle : contiene
    Concepto ||--o{ PresupuestoMensualDetalle : presupuesta
    PresupuestoMensual ||--o{ Gasto : imputa
    Concepto ||--o{ Gasto : clasifica
    ApplicationUser ||--o{ Gasto : carga
    ApplicationUser ||--o{ PresupuestoPersonal : posee
    ApplicationUser ||--o| SeguimientoGasto : configura
```

| Entidad (`Models/`) | Tabla (`DbSet`) | Campos clave | Reglas / índices |
|---|---|---|---|
| `ApplicationUser` (extiende `IdentityUser`) | `AspNetUsers` | `NombreCompleto`, `GoogleId`, `Activo`, `FechaAlta` | — |
| `Concepto` | `Conceptos` | `Nombre`, `Tipo` (`TipoConcepto`: Ingreso/Egreso), `Descripcion`, `Activo`, `EsDeuda`, `DiaVencimiento?` (1–31) | `Nombre` único. `EsDeuda` solo en egresos y `DiaVencimiento` solo en deudas (lo fuerza `ConceptoService`). Las dos columnas se agregan al arrancar con `ALTER TABLE ... ADD COLUMN IF NOT EXISTS` |
| `Rubro` | `Rubros` | `Nombre`, `Descripcion`, `Activo` | `Nombre` único |
| `ConceptoRubro` | `ConceptoRubros` | `ConceptoId` + `RubroId` (PK compuesta) | N a N, borrado en cascada |
| `PresupuestoMensual` | `PresupuestosMensuales` | `Anio`, `Mes`, `Observacion`, `FechaCreacion` | (`Anio`,`Mes`) único → un presupuesto por mes |
| `PresupuestoMensualDetalle` | `PresupuestosMensualesDetalle` | `PresupuestoMensualId`, `ConceptoId`, `ImportePresupuestado` | (`Presupuesto`,`Concepto`) único |
| `Gasto` | `Gastos` | `PresupuestoMensualId`, `ConceptoId`, `UsuarioId`, `Importe`, `Fecha`, `Descripcion`, `FechaCarga` | índices por presupuesto, usuario, concepto y fecha |
| `PresupuestoPersonal` | `PresupuestosPersonales` | `UsuarioId`, `Nombre`, `Descripcion`, `MontoObjetivo`, `MontoActual`, `Mes`, `Anio`, `Estado` (Activo/Completado/Cancelado) | (`UsuarioId`,`Nombre`,`Anio`,`Mes`) único |
| `SeguimientoGasto` | `SeguimientosGastos` | `UsuarioId`, `ConceptosSeleccionados` (IDs separados por coma, máx. 1000), `CantidadMeses` | `UsuarioId` único |

**Ojo:** "Gasto" se usa tanto para egresos como para ingresos; el tipo lo da `Concepto.Tipo`.

**DTOs de reportes:**

| DTO | Campos | Lo produce |
|---|---|---|
| `DeudaMesDto` | `ConceptoId`, `ConceptoNombre`, `Anio`, `Mes`, `Previsto`, `Pagado`, `DiaVencimiento`; calculados: `Pendiente` (previsto − pagado, mínimo 0), `Vencimiento`, `Estado(hoy)` → `EstadoDeuda` (Pendiente, Parcial, Vencida, Pagada, Impaga) | `PresupuestoService.GetDeudasAsync` |
| `CumplimientoDeudasMesDto` | `Anio`, `Mes`, `Previsto`, `Pagado` (cada deuda cuenta como mucho su previsto), `CantidadImpagas`, `EnCurso`; calculados `TieneDeudas`, `Porcentaje` | `PresupuestoService.GetCumplimientoDeudasAsync` |
| `ResumenConceptoDto` | `ConceptoNombre`, `Tipo`, `EsDeuda`, `Presupuestado`, `Gastado` (real), `Diferencia` (= previsto − real), `PorcentajeEjecucion` (real/previsto×100, 1 decimal; 0 si no hay previsto) | `PresupuestoService.GetResumenMensualAsync` |
| `ResumenRubroDto` | `RubroId?`, `RubroNombre`, `IngresosPresupuestados`, `IngresosReales`, `EgresosPresupuestados`, `EgresosReales`, `BalancePresupuestado`, `BalanceReal` (calculados) | `PresupuestoService.GetResumenPorRubroAsync` |
| `ComparativoMesDto` | `Mes`, `NombreMes`, ingresos/egresos/balance previstos y reales, `TieneDatos` | `PresupuestoService.GetComparativoAnualAsync` |
| `AporteUsuarioDto` | `UsuarioNombre`, `Tipo`, `Total`, `CantidadMovimientos` | `GastoService.GetAportePorUsuarioAsync` |
| `ConceptoAsignacionRubroDto` | `ConceptoId`, `ConceptoNombre`, `Tipo`, `Activo`, `Asignado` | `RubroService.GetConceptosConAsignacionAsync` |
| `SeguimientoMensualDto` | `Mes`, `Anio`, `TotalPresupuestado`, `TotalGastado` | `SeguimientoGastoService.GetSeguimientoAsync` |
| `EvolucionPresupuestoPersonalDto`, `ComparativoIngresosDto` | series mensuales del presupuesto personal | `PresupuestoPersonalService` |

---

## 5. Servicios (lógica de negocio)

Todos se registran como `Scoped` en `Program.cs` y reciben el `ApplicationDbContext` por constructor. No hay interfaces ni repositorios.

| Servicio | Responsabilidad | Métodos principales |
|---|---|---|
| `ConceptoService` | CRUD de conceptos y su asignación a rubros | `GetAllAsync(soloActivos?)`, `GetByIdAsync`, `ExisteNombreAsync`, `CreateAsync`, `UpdateAsync`, `ToggleActivoAsync`, `TieneGastosAsync`, `ActualizarRubrosAsync` |
| `RubroService` | CRUD de rubros y asignación de conceptos desde el rubro | `GetAllAsync(soloActivos?)`, `GetByIdAsync`, `ExisteNombreAsync`, `CreateAsync`, `UpdateAsync`, `ToggleActivoAsync`, `GetConceptosConAsignacionAsync`, `ToggleConceptoAsync` (devuelve si quedó asignado) |
| `PresupuestoService` | Presupuestos mensuales **y casi todos los reportes** | `GetByPeriodoAsync(anio, mes)`, `GetAllAsync`, `ExistePeriodoAsync`, `CrearAsync`, `ActualizarDetallesAsync`, `ActualizarObservacionAsync`, `GetMesAnteriorAsync`, `GetByIdAsync`, `GetResumenMensualAsync(anio, mes)`, `GetComparativoAnualAsync(anio)`, `GetResumenPorRubroAsync(anio, mes)`, `GetDeudasAsync(anio, mes)`, `GetDeudasAnioAsync(anio)`, `GetCumplimientoDeudasAsync(meses)` |
| `GastoService` | CRUD de gastos y totales | `GetByPeriodoAsync(anio, mes)` (ordenado por fecha descendente), `GetByIdAsync`, `GetTotalGastadoConceptoAsync`, `GetTotalGastadoConceptoSinGastoAsync`, `CrearAsync`, `ActualizarAsync`, `EliminarAsync`, `GetByPeriodoYConceptoAsync`, `GetAportePorUsuarioAsync` |
| `PresupuestoPersonalService` | Presupuesto personal **filtrado por el usuario logueado** | `GetAllByUserAsync(anio, mes?)`, `GetByIdAsync`, `ExisteNombreAsync`, `CrearAsync`, `ActualizarAsync`, `EliminarAsync`, `RegistrarAvanceAsync`, `GetEvolucionMensualAsync`, `GetComparativoIngresosMensualAsync`, `CopiarDelMesAnteriorAsync` |
| `SeguimientoGastoService` | Configuración y datos del seguimiento por usuario | `GetConfigAsync`, `GuardarConfigAsync(conceptoIds, meses)`, `GetSeguimientoAsync(conceptoIds, meses)` |
| `UsuarioService` | Listado y activar/desactivar usuarios (usa `UserManager`) | `GetAllAsync`, `ToggleActivoAsync` (devuelve el nuevo estado) |

Los servicios "por usuario" obtienen el ID con `IHttpContextAccessor` → claim `NameIdentifier` (método privado `GetUsuarioId()`).

Los métodos `Update`/`Actualizar` reciben la entidad tal como llegó del navegador: buscan la de la base y **copian solo los campos editables**, sin hacer `Update()` del objeto recibido. `GastoService` completa `Gasto.UsuarioNombre` (no es columna) con una consulta a la tabla de usuarios; `UsuarioService.GetAllAsync` devuelve `UsuarioDto`, nunca `ApplicationUser`.

### 5.1 API (`Api/ApiEndpoints.cs`) y clientes (`BlazorApp1_Gtos.Client/Api/`)

Las pantallas no usan los servicios directamente: llaman a la API, que a su vez llama al servicio.

- Un grupo por servicio: `/api/conceptos`, `/api/rubros`, `/api/gastos`, `/api/presupuestos`, `/api/presupuesto-personal`, `/api/seguimiento`, `/api/usuarios`. Todo exige sesión (`RequireAuthorization`).
- Sin sesión la API responde **401** (no redirige); el cliente recarga en `/login?returnUrl=...`.
- Un `InvalidOperationException` del servicio vuelve como **400** con el mensaje en texto, y el cliente lo relanza como `InvalidOperationException` con ese mensaje: las pantallas lo muestran igual que antes. Otros errores: 500 con un mensaje genérico (el detalle queda en el log).
- Un GET que no encuentra nada devuelve cuerpo vacío y el cliente lo convierte en `null`.
- JSON con `ReferenceHandler.IgnoreCycles` en los dos lados. Las listas inversas que ninguna pantalla usa (`Concepto.Detalles`, `Concepto.Gastos`, `PresupuestoMensual.Gastos`) llevan `[JsonIgnore]`.
- **Seguridad:** el `UsuarioId` de un gasto nuevo lo pone el servidor desde la sesión; los endpoints quitan las propiedades de navegación que llegan en el cuerpo antes de guardar.
- Cada servicio tiene su cliente (`ConceptoApi`, `RubroApi`, `GastoApi`, `PresupuestoApi`, `PresupuestoPersonalApi`, `SeguimientoApi`, `UsuarioApi`) con **los mismos métodos y firmas** que el servicio. En las páginas se inyecta con el nombre de antes: `@inject ConceptoApi ConceptoService`.
- Cada pedido a la API usa un `DbContext` nuevo: si una pantalla usa una propiedad de navegación (por ejemplo `gasto.PresupuestoMensual`), el servicio tiene que cargarla con `Include`.

---

## 6. Pantallas

Todas las páginas interactivas viven en `BlazorApp1_Gtos.Client/Components/Pages/` y llevan `@attribute [Authorize]` y `@rendermode @(new InteractiveWebAssemblyRenderMode(prerender: false))`. Sin sesión, `Routes.razor` (en el servidor) muestra `RedirectToLogin`. Login, Registro, Error y NotFound son páginas estáticas del servidor.

### 6.1 Comportamientos comunes

- **Sin botones de "Filtrar" ni "Ver…"**: cambiar el mes, un filtro o una selección recarga los datos al instante.
- **Navegación por mes**: las pantallas mensuales usan `<SelectorPeriodo>` (`‹ Noviembre 2026 ›` + "Este mes"). Arrancan en el mes actual salvo que la URL traiga `?mes=&anio=`.
- **Recarga sin saltos**: al cambiar de mes, el contenido anterior queda atenuado (`ui-cargando activo`) hasta que llegan los datos nuevos.
- **Avisos de éxito** (`ui-aviso`): se ocultan solos a los 3–4 segundos (con `StateHasChanged()` antes y después del `Task.Delay`).
- **Estados vacíos** (`<EstadoVacio>`): siempre dicen qué falta y ofrecen el botón para resolverlo.
- **Confirmaciones de borrado**: modal propio (`ui-modal`) que nombra lo que se borra y avisa que no se puede deshacer.

### 6.2 Catálogo

Componentes en `BlazorApp1_Gtos.Client/Components/Pages/`. "Servicios" lista los métodos que usa cada pantalla (a través de su cliente `XxxApi`).

| Menú | Ruta | Componente | Qué hace | Servicios |
|---|---|---|---|---|
| Inicio | `/` | `Home` | Disponible del mes, entró/salió/previsto, barra de uso con marca "hoy". Panel **Deudas de {mes}**: aviso si el mes anterior cerró con impagas; cifras (total, pagado, falta, vencido o próximo vencimiento); barra pagado/vencido/por pagar con marca de hoy; calendario de vencimientos; tabla con estado y botón "Pagar" (`/gastos/nuevo?conceptoId=`), que en el celular (≤ 640 px) pasa a lista y oculta calendario y gráfico; cumplimiento de los últimos 6 meses. Rubros que más necesitan atención y últimos 5 movimientos. Si no hay presupuesto del mes, ofrece crearlo. | `PresupuestoService.GetResumenMensualAsync`, `GetResumenPorRubroAsync`, `GetDeudasAsync` (mes actual y anterior), `GetCumplimientoDeudasAsync(6)`; `GastoService.GetByPeriodoAsync` |
| Gastos | `/gastos?mes=&anio=` | `Gastos/GastoList` | Movimientos del mes agrupados por día (Hoy, Ayer, "Lunes 10 de noviembre") con neto diario. Totales arriba. Filtros en memoria: búsqueda (concepto o descripción), Todos/Egresos/Ingresos, usuario. Editar y eliminar por fila. | `GastoService.GetByPeriodoAsync`, `EliminarAsync`; `UsuarioService.GetAllAsync` |
| — | `/gastos/nuevo?mes=&anio=&conceptoId=`, `/gastos/editar/{Id}` | `Gastos/GastoForm` | Concepto con buscador (`BuscadorSelect`), fecha, importe, descripción. Al elegir concepto muestra cuánto queda de lo previsto **en el mes de la fecha** con `BarraUso`. Si el concepto es deuda (gasto nuevo), propone como importe todo lo que falta pagar y avisa si se paga de más; `conceptoId` lo deja elegido. Al guardar vuelve a `/gastos?mes=&anio=` del mes de la fecha. | `GastoService.*`, `PresupuestoService.GetByPeriodoAsync`, `ConceptoService.GetAllAsync` |
| Presupuestos | `/presupuestos` | `Presupuestos/PresupuestoList` | Lista de meses presupuestados (marca "este mes"). Acciones: "Resumen" (abre el resumen mensual de ese mes) y "Ver y editar". | `PresupuestoService.GetAllAsync` |
| — | `/presupuestos/nuevo`, `/presupuestos/editar/{Id}` | `Presupuestos/PresupuestoForm` | Mes/año (solo al crear; avisa si ya existe), "Copiar conceptos e importes del mes anterior", observación, tabla de conceptos con importe editable y etiqueta "Deuda" (avisa si una deuda queda en $0), selector para agregar uno o todos los que faltan. Panel lateral fijo con totales y "Queda para ahorro". | `PresupuestoService.*`, `ConceptoService.GetAllAsync` |
| Seguimiento de gastos | `/seguimiento-gastos` | `Seguimiento/SeguimientoGastos` | Panel de conceptos como chips (buscador, Todos/Ninguno por grupo) + período 3/6/12 meses. Cada cambio guarda la configuración y recalcula: frase resumen, tabla mes a mes con `BarraUso` (marca "en curso" el mes actual) y gráfico. | `SeguimientoGastoService.*`, `ConceptoService.GetAllAsync` |
| Mi presupuesto personal | `/presupuesto-personal` | `PresupuestoPersonal/PresupuestoPersonalList` | Objetivos del usuario como tarjetas (monto acumulado de objetivo, barra, cuánto falta). Alcance "Un mes" o "Año completo". "Copiar del mes anterior", "Registrar avance" (modal), editar y eliminar. Dos gráficos de los últimos 6 meses. | `PresupuestoPersonalService.*` |
| — | `/presupuesto-personal/nuevo`, `/editar/{Id}` | `PresupuestoPersonal/PresupuestoPersonalForm` | Mes/año (solo al crear), nombre, descripción, monto objetivo, monto acumulado, estado (solo al editar). | `PresupuestoPersonalService.*` |
| Resumen mensual | `/reportes/resumen-mensual?mes=&anio=` | `Reportes/ResumenMensual` | Frase con el balance del mes y dos barras a la misma escala (ingresos contra egresos). Tabla **Deudas** del mes (previsto, pagado, falta, estado; en meses pasados lo pendiente figura "Impaga"). Vista "Por concepto" (egresos primero; solo conceptos con movimientos; etiqueta "Deuda") o "Por rubro" (con enlace al detalle). | `PresupuestoService.GetResumenMensualAsync`, `GetResumenPorRubroAsync`, `GetDeudasAsync` |
| Resumen por rubro | `/reportes/resumen-rubros` | `Reportes/ResumenRubros` | Cifras del mes y tabla ingresos/egresos/balance por rubro, con enlace al detalle. | `PresupuestoService.GetResumenPorRubroAsync` |
| Egresos por rubro | `/reportes/dona-egresos-rubros` | `Reportes/DonaEgresosRubros` | Dona con la distribución de egresos del mes y tabla con importe y porcentaje (misma paleta). | `PresupuestoService.GetResumenPorRubroAsync` |
| Detalle por concepto | `/reportes/detalle-concepto?rubroId=&mes=&anio=` | `Reportes/DetalleConcepto` | Filtro opcional por rubro + concepto (agrupado por tipo). Al elegir concepto carga: previsto, real, disponible/excedido, `BarraUso` y la lista de movimientos. | `GastoService.GetByPeriodoYConceptoAsync`, `PresupuestoService.GetByPeriodoAsync`, `ConceptoService.GetAllAsync`, `RubroService.GetAllAsync`, `GetByIdAsync` |
| Aporte por usuario | `/reportes/aporte-usuario` | `Reportes/AporteUsuario` | Cifras del mes, tabla por integrante (ingresos, egresos, neto, parte de los egresos, movimientos) y gráfico de barras. | `GastoService.GetAportePorUsuarioAsync` |
| Comparativo anual | `/reportes/comparativo-anual` | `Reportes/ComparativoAnual` | Selector de año. Cifras del año y tabla de 12 meses: ingresos/egresos/balance previstos y reales y desvío (balance real − previsto). Rojo: egresos excedidos; ámbar: ingresos por debajo de lo previsto. Si hay deudas: panel **Deudas del año** (cifras de los meses cerrados, barras por mes con pagado/impago o vencido/por pagar y etiqueta al pasar el mouse, mapa de cumplimiento por deuda con racha de impagas seguidas) y columna **Deudas** en la tabla (% pagado dentro del mes). | `PresupuestoService.GetComparativoAnualAsync`, `GetDeudasAnioAsync` |
| Conceptos | `/conceptos` | `Conceptos/ConceptoList` | Tabla con tipo (y etiqueta "Deuda · día N"), rubros y estado. Filtros: búsqueda, tipo, rubro (en memoria) y estado (consulta a la base; por defecto "Solo activos"). Editar y activar/desactivar. | `ConceptoService.GetAllAsync`, `ToggleActivoAsync`; `RubroService.GetAllAsync` |
| — | `/conceptos/nuevo`, `/conceptos/editar/{Id}` | `Conceptos/ConceptoForm` | Nombre, tipo (dos opciones en tarjeta), casilla "Es una deuda" y día de vencimiento opcional (solo egresos), descripción y, al editar, rubros (casillas). | `ConceptoService.*`, `RubroService.GetAllAsync` |
| Rubros | `/rubros` | `Rubros/RubroList` | Tabla con filtro Activos/Inactivos/Todos. Acciones: Conceptos, Editar, Activar/Desactivar. | `RubroService.GetAllAsync`, `ToggleActivoAsync` |
| — | `/rubros/nuevo`, `/rubros/editar/{Id}` | `Rubros/RubroForm` | Nombre y descripción. | `RubroService.*` |
| — | `/rubros/{RubroId}/conceptos` | `Rubros/RubroConceptos` | Interruptor por concepto que lo agrega o quita del rubro al instante. Búsqueda y filtro Todos/Asignados/Sin asignar. | `RubroService.GetByIdAsync`, `GetConceptosConAsignacionAsync`, `ToggleConceptoAsync` |
| Usuarios | `/usuarios` | `Usuarios/UsuarioList` | Tabla con email, forma de ingreso (Google o email y contraseña), alta y estado. Activar/desactivar. | `UsuarioService.*` |
| (público) | `/login?returnUrl=&error=` | `Login` | Google + formulario que hace POST a `/auth/login`. Página estática (sin interactividad). | — |
| (público) | `/registro` | `Registro` | Formulario estático de alta (nombre, email, contraseña) que se envía a `POST /auth/registro`. | `AuthController.Registro` |


### 6.3 Menú lateral

Se define como datos en `Components/Layout/NavMenu.razor` (arreglo `Grupos`): cada ítem es `new("Texto", "ruta", "icono-bootstrap")`. Grupos actuales: (sin título) Inicio · **Día a día** · **Reportes** · **Configuración**. Para agregar una pantalla al menú se agrega una línea ahí; el ícono es el nombre de Bootstrap Icons sin el prefijo `bi-` (catálogo en icons.getbootstrap.com).

---

## 7. Sistema de interfaz

Todo el aspecto visual sale de **`wwwroot/app.css`** (global) y de unos pocos componentes en **`BlazorApp1_Gtos.Client/Components/Shared/`**. Regla: una pantalla nueva no define colores, bordes ni tipografía propios; usa lo que sigue.

### 7.1 Tokens (variables CSS en `:root`)

| Variable | Valor | Uso |
|---|---|---|
| `--ui-tinta` | `#1e293b` | texto principal |
| `--ui-suave` | `#64748b` | texto secundario, etiquetas de columnas |
| `--ui-linea` | `#e2e8f0` | bordes y separadores |
| `--ui-lienzo` | `#f4f6f9` | fondo de la página |
| `--ui-superficie` / `--ui-hundido` | `#fff` / `#f8fafc` | paneles / fondos de controles y filas |
| `--ui-marca` | `#10234a` | barra lateral y pantalla de ingreso |
| `--ui-acento` (+`-suave`) | `#1e40af` | acciones, selección y **egresos** |
| `--ui-ingreso` (+`-suave`) | `#15803d` | **ingresos** y valores positivos |
| `--ui-alerta` (+`-suave`) | `#b45309` | cerca del límite (≥ 90 %) |
| `--ui-peligro` (+`-suave`) | `#be123c` | excedido, negativo, eliminar |
| `--ui-radio` / `--ui-radio-control` | `.75rem` / `.5rem` | paneles / controles |
| `--ui-fuente` | Public Sans | toda la app; los números son tabulares |

Los colores de Bootstrap (`--bs-primary`, `--bs-success`, `--bs-danger`, `--bs-warning`, bordes, radios, fuente) están redefinidos con estos valores, así que `btn-primary`, `alert-*`, `form-control`, etc. ya salen con el estilo de la app.

**Significado fijo de los colores:** azul = egreso o acción; verde = ingreso o saldo a favor; rojo = excedido, negativo o borrar; ámbar = alerta.

### 7.2 Componentes compartidos (`BlazorApp1_Gtos.Client/Components/Shared/`)

| Componente | Parámetros | Qué renderiza |
|---|---|---|
| `EncabezadoPagina` | `Titulo` (obligatorio), `Descripcion`, `VolverA` (url), `VolverTexto` (por defecto "Volver"), `ChildContent` (acciones a la derecha) | Título h1, descripción y enlace "← Volver". |
| `SelectorPeriodo` | `Mes`, `Anio`, `SoloAnio` (bool), `Cambio` (`EventCallback<(int Mes, int Anio)>`) | `‹ Noviembre 2026 ›` + "Este mes"/"Este año" cuando no es el actual. Uso: `<SelectorPeriodo Mes="mes" Anio="anio" Cambio="CambiarPeriodo" />` con `private async Task CambiarPeriodo((int Mes, int Anio) p) { (mes, anio) = p; await Cargar(); }`. |
| `BarraUso` | `Porcentaje` (`decimal?`, 100 = justo lo previsto; `null` muestra "Sin previsto"), `EsIngreso` | Barra que llega hasta 150 % con marca vertical en el 100 % y el porcentaje. Egreso: azul, ámbar ≥ 90 %, rojo > 100 %. Ingreso: siempre verde. |
| `EstadoVacio` | `Mensaje` (obligatorio), `Icono` (nombre Bootstrap Icons), `ChildContent` (botón) | Recuadro punteado centrado. |
| `Etiqueta` | `Tipo` (`TipoConcepto`) | Píldora "Ingreso" (verde) o "Egreso" (azul). |
| `EtiquetaDeuda` | `Deuda` (`DeudaMesDto`, obligatorio), `Hoy` (por defecto hoy) | Píldora de estado: Pagada (verde), Pendiente (neutra), Pago parcial (ámbar), Vencida o Impaga (rojo). |
| `BuscadorSelect<TItem>` | `Items`, `ItemText`, `ItemValue`, `@bind-Valor`, `OnSeleccionado`, `Placeholder` | Combo con búsqueda por texto y teclado. |
| `InputDecimal` | hereda de `InputBase<decimal>`; acepta `id`, `class` y demás atributos | Input de importes con formato `1.234,50`. |
| `RedirectToLogin` | — | Redirige a `/login?returnUrl=...`. |

**`Formato` (`BlazorApp1_Gtos.Shared/Formato.cs`, namespace `BlazorApp1_Gtos.Components.Shared`)** — usar siempre en lugar de `ToString("C")` o formatos sueltos:

| Método | Resultado |
|---|---|
| `Formato.Pesos(1234567m)` | `$ 1.234.567` |
| `Formato.PesosConCentavos(x)` | `$ 1.234,50` |
| `Formato.PesosConSigno(x)` | `+$ 1.000` / `−$ 1.000` |
| `Formato.PesosNegativo(x)` | `$ 1.000` / `−$ 1.000` (signo solo si es negativo) |
| `Formato.NombreMes(11)` / `MesCorto(11)` | `Noviembre` / `Nov` |
| `Formato.Periodo(11, 2026)` | `Noviembre 2026` |
| `Formato.Fecha(d)` / `FechaLarga(d)` | `16/11/2026` / `16 de noviembre` |
| `Formato.Porcentaje(87.4m)` | `87 %` |
| `Formato.Capitalizar(s)`, `Formato.Ar` | primera letra en mayúscula / `CultureInfo("es-AR")` |

### 7.3 Clases CSS (`ui-*`)

| Clase | Para qué |
|---|---|
| `ui-pagina` (+ `angosta`) | Contenedor de cada página (máx. 1180 px; 760 px para formularios). |
| `ui-head`, `ui-title`, `ui-lead` | Los genera `EncabezadoPagina`. |
| `ui-filtros`, `ui-filtros-grupo`, `ui-buscar` | Barra de filtros debajo del encabezado. |
| `ui-seg` + `ui-seg-op` (+ `activo`) | Control segmentado (Todos/Egresos/Ingresos, 3/6/12 meses). Usar `role="radiogroup"`/`role="radio"` + `aria-checked`. |
| `ui-pila` | Columna de paneles con separación uniforme. |
| `ui-panel` (+ `sin-relleno`), `ui-panel-head`, `ui-h2`, `ui-h3` | Paneles blancos. `sin-relleno` para tablas que pegan al borde. |
| `ui-cifras` (`<dl>`) | Fila de cifras clave (dt = etiqueta, dd = valor). |
| `ui-tabla` | Tabla estándar. Celdas: `num` (derecha, sin cortes), `centro`, `acciones`, `tenue`; filas: `inactiva`. La primera columna va como `<th scope="row">`. Envolver en `<div class="table-responsive">`. |
| `ui-tabla-apilable` | Se suma a `ui-tabla`: en el celular (≤ 640 px) cada fila pasa a ser una tarjeta con el `<th scope="row">` como título y cada `<td data-label="Columna">` en su renglón con esa etiqueta. Un `<td>` sin `data-label` se ve como texto común; uno vacío no se muestra. Usada en Resumen mensual y en Comparativo anual. |
| `ui-accion` (+ `peligro`, `neutra`) | Botones de texto para acciones de fila. |
| `ui-etiqueta` (+ `ingreso`, `egreso`, `activo`, `alerta`, `peligro`, `sin-punto`), `ui-etiquetas` | Píldoras de estado. |
| `ui-col-barra`, `ui-barra*` | Columna y piezas de la barra de uso (las arma `BarraUso`). |
| `ui-form`, `ui-form-fila`, `ui-form-acciones`, `ui-requerido`, `ui-ayuda`, `ui-casillas`, `ui-opcion` | Formularios: columna con separación, fila de campos que se acomoda sola, pie con Cancelar/Guardar, asterisco, texto de ayuda, lista de casillas, opción radio en tarjeta. |
| `ui-aviso` | Aviso verde de éxito. Para errores: `alert alert-danger`. |
| `ui-vacio` | Lo genera `EstadoVacio`. |
| `ui-cargando` (+ `activo`) | Atenúa el contenido mientras recarga. |
| `ui-modal`, `ui-modal-titulo` | Fondo y título de los modales propios. |
| `ui-grafico` (+ `alto`) | Contenedor de 300/340 px de alto para un `<canvas>`. |
| `ui-muted`, `ui-nota`, `tenue`, `pos`, `neg`, `alerta`, `ui-muestra` | Texto secundario, notas al pie, colores de valor, cuadradito de color de leyenda. |
| `ui-acceso*`, `ui-marca*`, `ui-nav-*`, `ui-usuario`, `ui-avatar` | Pantallas de ingreso, barra lateral y barra superior. |

Estilos que solo usa una pantalla van en su `.razor.css` con un prefijo propio (`mov-` Gastos, `res-` Resumen mensual, `seg-` Seguimiento, `pre-` PresupuestoForm, `gas-` GastoForm, `pp-` Presupuesto personal, `ini-` Inicio, `dona-`, `det-`). Ojo: el CSS aislado de Blazor **no** llega a elementos de componentes hijos; para estilizar algo dentro de `BarraUso`, `EstadoVacio`, etc. hay que hacerlo en `app.css`.

### 7.4 Gráficos (`wwwroot/js/charts.js`)

Al inicio del archivo se fijan los valores por defecto de Chart.js: fuente Public Sans, colores neutros, tooltip oscuro y **`maintainAspectRatio = false`** (por eso cada `<canvas>` debe estar dentro de un `<div class="ui-grafico">`).

| Función (`window.sagfCharts`) | Parámetros | Gráfico | La usa |
|---|---|---|---|
| `crearSeguimiento` | `canvasId, labels, presupuestadoData, gastadoData` | Curva de gastado con el área sombreada (punto y tramo en rojo si el mes supera lo previsto) + curva punteada de previsto | Seguimiento de gastos |
| `crearGraficoUsuarios` | `canvasId, labels, ingresosData, egresosData` | Barras agrupadas (verde ingresos, azul egresos) | Aporte por usuario |
| `crearDona` | `canvasId, labels, data, colors` | Dona | Egresos por rubro (paleta en `DonaEgresosRubros.Paleta`) |
| `crearEvolucion` | `canvasId, labels, objetivoData, actualData` | Líneas objetivo contra acumulado | Mi presupuesto personal |
| `crearIngresosVsPagado` | `canvasId, labels, pagadoData, ingresosData` | Barras pagado contra ingresos | Mi presupuesto personal |
| `destruir` | `canvasId` | Libera el gráfico | `DisposeAsync` de cada página con gráfico |

Patrón en la página: marcar `graficoListo = true` al terminar de cargar datos y, en `OnAfterRenderAsync`, si está en `true`, ponerlo en `false` y llamar a `JS.InvokeVoidAsync("sagfCharts.<fn>", ...)`. En `DisposeAsync`, llamar a `destruir` dentro de `try/catch (JSDisconnectedException)`.

### 7.5 Celular

Punto de quiebre principal: **641 px**. Por debajo: la barra lateral se vuelve un botón ☰, los filtros y los botones del encabezado se apilan a lo ancho, y los paneles laterales (Seguimiento, PresupuestoForm) pasan arriba o abajo. Las tablas anchas (Comparativo anual, Resumen mensual) se deslizan de costado dentro de `table-responsive`. Para probar: Chrome → `F12` → `Ctrl+Shift+M`.

### 7.6 Textos

Español rioplatense con voseo ("Cargá", "Elegí"), oraciones con mayúscula solo inicial ("Nuevo concepto", no "Nuevo Concepto"), sin emojis ni MAYÚSCULAS. Los botones dicen la acción concreta ("Guardar gasto", "Eliminar objetivo") y los avisos repiten ese verbo ("Se eliminó el gasto…"). Los errores explican qué pasó y cómo seguir.

---

## 8. Autenticación y seguridad

- El login **no** se hace dentro de Blazor sino con un controlador MVC (`AuthController`, ruta base `/auth`), porque la cookie de Identity necesita una respuesta HTTP real:
  - `POST /auth/login` — email + contraseña (cookie persistente).
  - `POST /auth/registro` — valida la lista blanca, crea la cuenta e inicia sesión. Si falla vuelve a `/registro?error=...` con el nombre y el email (nunca la contraseña).
  - `GET /auth/google-login` → `GET /auth/google-callback` — Google OAuth; si el usuario no existe se crea solo.
  - `POST|GET /auth/logout` (botón "Cerrar sesión" de la barra superior).
- **Lista blanca de emails:** `appsettings.json → EmailsAutorizados`. Si la lista está vacía, entra cualquiera. Se valida en el login local y en el de Google.
- Google OAuth solo se registra si `Authentication:Google:ClientId` y `ClientSecret` tienen valor.
- **No hay roles**: cualquier usuario autenticado ve todo y puede activar/desactivar a otros usuarios (pendiente C-01/C-05 en `docs/MejorasCU.md`).
- Las claves de Data Protection se guardan en `/tmp/DataProtectionKeys` (en Cloud Run se pierden al reiniciar → las sesiones se invalidan).

---

## 9. Configuración y ejecución

### Connection string
`Program.cs` lee `ConnectionStrings:DefaultConnection`. Si está vacía, usa:
```
Host=localhost;Database=sagf;Username=postgres;Password=postgres;SSL Mode=Disable;
```
- En desarrollo va en `appsettings.Development.json` (ignorado por git) y apunta a la base local `sagf` del contenedor Docker `sagf-postgres` (puerto 5432, usuario y clave `postgres`). Esa base es una copia de Neon que se actualiza con `scripts/actualizar-base-local.ps1`: el script lee Neon (dirección `postgresql://...` en la variable de usuario `SAGF_NEON_URL`) y reemplaza la base local completa. Para conectar la app a Neon, el formato debe ser **clave=valor**, no URI: `Host=ep-xxx-pooler....neon.tech;Port=5432;Database=neondb;Username=neondb_owner;Password=...;SSL Mode=Require;Channel Binding=Require;`. La cadena `postgresql://...` que copia la consola de Neon **no** la acepta Npgsql y hay que convertirla.
- En producción llega por variable de entorno `ConnectionStrings__DefaultConnection` (y `Authentication__Google__ClientId` / `__ClientSecret`). Los secretos **no** van en `appsettings.json`.
- Si apuntás a Neon desde tu máquina, estás trabajando sobre **datos reales de producción**.

### Correr local
```bash
cd BlazorApp1_Gtos/BlazorApp1_Gtos
dotnet run --launch-profile https   # https://localhost:7120
dotnet run                          # http://localhost:5289
```
Scripts en `BlazorApp1_Gtos/` (un nivel arriba del proyecto; se ejecutan desde ahí, por ejemplo `..\SAGF.bat` si estás en la carpeta del proyecto):

| Script | Qué hace |
|---|---|
| `INICIAR.bat` | Abre el navegador en https://localhost:7120 y ejecuta `dotnet run --launch-profile https`. |
| `SAGF.bat` | Menú: 1 iniciar, 2 setup completo (certificado, restore, build, migraciones, iniciar), 3 compilar, 4 limpiar, 5 restaurar, 6 estado, 7 certificado HTTPS, 8 abrir navegador. |
| `run.bat` | `dotnet run` (perfil http) o `build` / `clean` / `restore` / `migrate`. |
| `ConfigurarHTTPS.bat` | Genera y confía el certificado de desarrollo (como administrador). |

> `IniciarSAGF_Setup.bat`, que menciona el README viejo, no existe. La opción "migraciones" de los scripts (`dotnet ef database update`) no aplica: no hay migraciones.

**Error "El archivo se ha bloqueado por: BlazorApp1_Gtos (PID)" al compilar:** hay otra instancia de la app corriendo. Detenerla con `Ctrl+C` o `Get-Process BlazorApp1_Gtos | Stop-Process`.

**Advertencias RZ10012** (`ResourcePreloader` en `App.razor`, `Pages.NotFound` en `Routes.razor`): son preexistentes y no impiden compilar ni ejecutar.

### Docker / deploy
- `docker build` desde la raíz usa el `Dockerfile` (publica en Release y expone 8080).
- El deploy a Cloud Run está documentado en `docs/DEPLOY_Gastos_Cloud.md`. `wwwroot/lib/` está en `.gitignore` pero `.gcloudignore` lo incluye a propósito (sin él, Bootstrap da 404 en producción).

### Arranque de la base de datos (importante)
En `Program.cs`, al iniciar:
1. `db.Database.EnsureCreated()` — crea el esquema **si la base no existe**. **No hay migraciones de EF**.
2. En Postgres, crea la tabla `SeguimientosGastos` si falta (`CREATE TABLE IF NOT EXISTS`): se agregó al modelo después de crear la base de Neon y `EnsureCreated()` no agrega tablas a una base existente. **Si se agrega otra tabla sin adoptar migraciones, seguir este mismo patrón.**
3. En Postgres, un bloque SQL **realinea las secuencias de identidad** (`setval`) de todas las tablas con columna `Id` (necesario por la migración desde SQLite con IDs explícitos).
4. `Npgsql.EnableLegacyTimestampBehavior` está activado para que las fechas `DateTime` sin `Kind=Utc` no rompan al guardar.

---

## 10. Reglas de negocio relevantes

- **Un presupuesto por mes** (índice único `Anio`+`Mes`). El formulario permite copiar conceptos e importes del mes anterior (`GetMesAnteriorAsync`).
- **Un gasto siempre pertenece a un presupuesto mensual**: al guardar, `GastoForm` busca el presupuesto del mes/año de la **fecha** del gasto; si no existe, **no deja guardar** ("Cree el presupuesto primero").
- Un concepto del presupuesto que ya tiene gastos **debería** no poderse quitar (`TieneGastos`), pero la marca no se carga y hoy se puede quitar (hallazgo H-03 de `docs/CASOS_DE_USO.md`).
- **Deudas** (`Concepto.EsDeuda`, solo egresos): en cada mes, pendiente = previsto − pagado en ese presupuesto. Estado: Pagada si no falta nada; **Impaga** si terminó el mes con saldo; Vencida si pasó el día de vencimiento; si no, Parcial o Pendiente. Lo impago **no se arrastra** al mes siguiente (ese presupuesto ya trae el acumulado): solo se informa en el resumen de su mes y en un aviso de Inicio. Las deudas con previsto en 0 no se listan. Cada pago cuenta en el mes de su fecha, como cualquier gasto.
- Conceptos y rubros **no se borran**, se activan/desactivan. Solo los conceptos activos aparecen al cargar gastos y en Seguimiento.
- En el **Resumen por Rubro**, un concepto con varios rubros suma en **cada uno** de ellos; los conceptos sin rubro activo van a "SIN RUBRO".
- **Resumen mensual por concepto**: lista solo los conceptos con movimientos en el mes (`Gastado != 0`). Un concepto presupuestado sin movimientos no aparece en la tabla, pero sí cuenta en los totales del balance superior (que usa todos los conceptos).
- **Diferencia** en los reportes = previsto − real. En egresos, negativo = excedido (rojo); en ingresos, negativo = se cobró más (verde).
- **Presupuesto Personal**: por usuario; "Copiar del mes anterior" duplica los ítems con `MontoActual = 0` y estado `Activo`, salteando los nombres que ya existan en el mes destino.
- **Seguimiento**: "gastado" suma los gastos de **todos** los usuarios; la selección y la cantidad de meses se guardan en cada cambio.
- Los reportes de "últimos N meses" (Seguimiento, Presupuesto Personal) usan `DateTime.Now` del servidor.
- Formato: siempre `es-AR` a través de `Formato` (montos sin decimales en pantallas y reportes).

---

## 11. Cómo hacer modificaciones típicas

### Agregar un campo a una entidad existente
1. Agregar la propiedad en `BlazorApp1_Gtos.Shared/Models/<Entidad>.cs`.
2. Si necesita índice, precisión decimal o largo máximo, configurarlo en `ApplicationDbContext.OnModelCreating`.
3. **Actualizar la base a mano**: con `EnsureCreated()` y sin migraciones, una base **existente (Neon) no se actualiza sola**. Correr `ALTER TABLE "Tabla" ADD COLUMN "Campo" ...` en Neon (y en la base local), o adoptar migraciones de EF (`dotnet ef migrations add Inicial` + cambiar `EnsureCreated()` por `Migrate()`).
4. Si es editable, copiarlo en el método `Update`/`Actualizar` del servicio (copia campo por campo) y mostrarlo en el `Form`/`List` correspondiente.

### Agregar una entidad / módulo nuevo (ej. "Cuentas")
1. `BlazorApp1_Gtos.Shared/Models/Cuenta.cs` + `public DbSet<Cuenta> Cuentas => Set<Cuenta>();` y su configuración en `ApplicationDbContext`.
2. Crear la tabla en la base existente (punto anterior).
3. `Services/CuentaService.cs` siguiendo el patrón de `RubroService`; registrarlo en `Program.cs` con `AddScoped`.
4. Endpoints en `Api/ApiEndpoints.cs` (`MapCuentas(api.MapGroup("/cuentas"))`) y cliente `CuentaApi` en `BlazorApp1_Gtos.Client/Api/Clientes.cs`, registrado en el `Program.cs` del cliente.
5. Páginas `BlazorApp1_Gtos.Client/Components/Pages/Cuentas/CuentaList.razor` y `CuentaForm.razor` con las plantillas de abajo.
6. Agregar una línea al arreglo `Grupos` de `NavMenu.razor` y, si corresponde, un acceso en `Home.razor` (arreglo `Grupos` del inicio).

**Plantilla de listado:**
```razor
@page "/cuentas"
@attribute [Microsoft.AspNetCore.Authorization.Authorize]
@rendermode @(new InteractiveWebAssemblyRenderMode(prerender: false))
@inject CuentaApi CuentaService
@inject NavigationManager Nav

<PageTitle>Cuentas</PageTitle>

<div class="ui-pagina">
    <EncabezadoPagina Titulo="Cuentas" Descripcion="Qué es esto, en una línea, para quien lo usa.">
        <button class="btn btn-primary" @onclick='() => Nav.NavigateTo("/cuentas/nueva")'>
            <i class="bi bi-plus-lg" aria-hidden="true"></i>Nueva cuenta
        </button>
    </EncabezadoPagina>

    @if (items is null)
    {
        <p class="ui-muted">Cargando cuentas…</p>
    }
    else if (!items.Any())
    {
        <EstadoVacio Icono="bank" Mensaje="Todavía no hay cuentas." />
    }
    else
    {
        <section class="ui-panel sin-relleno">
            <div class="table-responsive">
                <table class="ui-tabla">
                    <thead>
                        <tr>
                            <th scope="col">Cuenta</th>
                            <th scope="col" class="num">Saldo</th>
                            <th scope="col" class="acciones"><span class="visually-hidden">Acciones</span></th>
                        </tr>
                    </thead>
                    <tbody>
                        @foreach (var c in items)
                        {
                            <tr>
                                <th scope="row">@c.Nombre</th>
                                <td class="num">@Formato.Pesos(c.Saldo)</td>
                                <td class="acciones">
                                    <button class="ui-accion" @onclick='() => Nav.NavigateTo($"/cuentas/editar/{c.Id}")'>Editar</button>
                                </td>
                            </tr>
                        }
                    </tbody>
                </table>
            </div>
        </section>
    }
</div>
```

**Plantilla de formulario:**
```razor
<div class="ui-pagina angosta">
    <EncabezadoPagina Titulo="@(Id.HasValue ? "Editar cuenta" : "Nueva cuenta")" VolverA="/cuentas" VolverTexto="Cuentas" />

    <section class="ui-panel">
        <EditForm Model="modelo" OnValidSubmit="Guardar" class="ui-form">
            <DataAnnotationsValidator />
            <div>
                <label class="form-label" for="cta-nombre">Nombre<span class="ui-requerido">*</span></label>
                <InputText id="cta-nombre" class="form-control" @bind-Value="modelo.Nombre" />
                <ValidationMessage For="() => modelo.Nombre" />
            </div>
            <div class="ui-form-acciones">
                <button type="button" class="btn btn-outline-secondary" @onclick="Cancelar">Cancelar</button>
                <button type="submit" class="btn btn-primary">Guardar cuenta</button>
            </div>
        </EditForm>
    </section>
</div>
```

### Agregar un reporte
1. DTO en `BlazorApp1_Gtos.Shared/Models/`.
2. Método de consulta en el servicio (los reportes de presupuesto viven en `PresupuestoService`), su endpoint en `Api/ApiEndpoints.cs` y el método equivalente en el cliente (`Clientes.cs`).
3. Página en `BlazorApp1_Gtos.Client/Components/Pages/Reportes/` con `EncabezadoPagina` + `SelectorPeriodo`, cifras en `ui-cifras` y tabla `ui-tabla`. Línea en el grupo "Reportes" de `NavMenu.razor`.
4. Si lleva gráfico: función en `window.sagfCharts` (colores de los tokens: `#1e40af`, `#15803d`, `#be123c`, `#94a3b8`), `<div class="ui-grafico"><canvas id="..."></canvas></div>` y el patrón de la sección 7.4.

### Datos por usuario
Seguir el patrón de `PresupuestoPersonalService`: inyectar `IHttpContextAccessor`, obtener el `UsuarioId` desde el claim `NameIdentifier` y **filtrar siempre** por ese ID (también en `GetById`, `Actualizar` y `Eliminar`).

### Fechas
Postgres + modo legacy: al guardar fechas que vienen de un `<input type="date">`, el código hace `DateTime.SpecifyKind(fecha, DateTimeKind.Utc)`. Mantener ese patrón para evitar `DbUpdateException`.

### Autorizar un nuevo email
Agregarlo a `EmailsAutorizados` en `appsettings.json` (o por variable de entorno `EmailsAutorizados__2=...`) y redeployar.

---

## 12. Deuda técnica y puntos de atención

| # | Tema | Detalle | Dónde |
|---|---|---|---|
| 1 | Sin migraciones | `EnsureCreated()` no aplica cambios de esquema a una base existente. Cualquier cambio de modelo requiere SQL manual. | `Program.cs` |
| 2 | Sin roles | Cualquier usuario puede desactivar a otros (y a sí mismo). `Activo = false` **no impide** iniciar sesión: el login no lo valida. | `UsuarioService`, `AuthController` |
| 3 | Mensaje contradictorio | Al cambiar la fecha de un gasto a un mes sin presupuesto, el aviso dice "Podra guardar el gasto…", pero luego `Guardar()` lo bloquea ("Cree el presupuesto primero"). | `Gastos/GastoForm.razor` (`OnFechaCambiada` vs. `Guardar`) |
| 6 | Consultas N+1 | Los reportes de "últimos N meses" hacen una consulta por mes. Si crecen los datos, agrupar en una sola. | `SeguimientoGastoService.GetSeguimientoAsync`, `PresupuestoPersonalService` |
| 7 | Sin tests | No hay proyecto de pruebas. Los casos de prueba están solo en `Documentacion/04-CasosDePrueba.md`. | — |
| 8 | Dependencias por CDN | Chart.js, Public Sans y Bootstrap Icons se cargan de internet. Sin conexión: sin gráficos, fuente del sistema y sin íconos. Se podrían servir desde `wwwroot/lib`. | `Components/App.razor` |
| 9 | Data Protection en `/tmp` | En Cloud Run se pierden las claves al reiniciar y hay que volver a iniciar sesión. | `Program.cs` |
| 10 | Docs de planificación | `Documentacion/` (especificaciones, casos de uso, planificación) describe el diseño original; puede mencionar cosas que no se implementaron, como roles. Lo implementado es lo que figura en este documento. | `Documentacion/` |
| 11 | Primera carga más pesada | La primera vez se descarga el runtime de .NET para WebAssembly (algunos MB; después queda en caché). Las pantallas no se prerenderizan (`prerender: false`), así que hasta que arranca se ve el layout sin contenido. | `Program.cs` del cliente, páginas |
| 15 | Redirecciones con `returnUrl` | `AuthController` hace `Redirect(returnUrl)` sin validar que sea una URL local. Conviene usar `LocalRedirect` o `Url.IsLocalUrl`. | `Controllers/AuthController.cs` |
| 13 | Guardado en cada clic | Seguimiento de gastos escribe la configuración en la base en cada cambio de selección. Con pocos usuarios no importa. | `SeguimientoGastos.razor` |
| 14 | `NombreMes` locales | `PresupuestoPersonalList/Form` y `PresupuestoForm` todavía tienen su propio `NombreMes` (para mensajes y etiquetas de gráficos). Se pueden reemplazar por `Formato.NombreMes`. | esas páginas |

---

## 13. Documentación existente para profundizar

| Archivo | Contenido |
|---|---|
| `CLAUDE.md` | Reglas cortas para agentes de IA (comandos, arquitectura, convenciones). |
| `Documentacion/01-EspecificacionesGenerales.md` | Especificación funcional general |
| `Documentacion/02-ModeloDatos.md` | Modelo de datos |
| `Documentacion/03-CasosDeUso.md` / `docs/CASOS_DE_USO.md` | Casos de uso (CU-01 … CU-25) |
| `Documentacion/04-CasosDePrueba.md` | Casos de prueba |
| `Documentacion/05-Planificacion.md`, `06-ChecklistGeneral.md` | Planificación y checklist |
| `docs/MejorasCU.md` | Mejoras pendientes a los casos de uso (seguridad, validaciones) |
| `docs/DEPLOY_Gastos_Cloud.md` | Deploy a Google Cloud Run + Neon |
| `docs/MigrarSQLaNEONPostgres.md` | Migración de SQLite a Neon |
| `docs/PROGRAMACION_PREVIA_DEPLOY.md` | Cambios de código previos al deploy |
