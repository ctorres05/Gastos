# Planificacion de Desarrollo — SAGF

## Orden de Ejecucion por Fases

---

### Fase 1 — Infraestructura Base
**Objetivo:** Tener el proyecto Blazor corriendo con base de datos SQLite y autenticacion configurada.

| Tarea | Descripcion | Criticidad |
|-------|-------------|------------|
| T01   | Configurar proyecto Blazor Web App .NET 10 | Alta |
| T02   | Instalar y configurar Entity Framework Core con SQLite | Alta |
| T03   | Crear las entidades del modelo de datos (segun 02-ModeloDatos.md) | Alta |
| T04   | Crear ApplicationDbContext y migracion inicial | Alta |
| T05   | Configurar Google OAuth 2.0 con ASP.NET Identity | Alta |
| T06   | Crear pantalla de Login con boton "Ingresar con Google" | Alta |
| T07   | Crear middleware de verificacion de usuario registrado | Alta |

---

### Fase 2 — Modulo de Conceptos
**Objetivo:** El administrador puede gestionar el catalogo de conceptos.

| Tarea | Descripcion | Criticidad |
|-------|-------------|------------|
| T08   | ABM de Conceptos (Alta, Baja logica, Modificacion) | Alta |
| T09   | Listado de conceptos con filtro por tipo y estado | Media |
| T10   | Validacion de nombre duplicado | Alta |

---

### Fase 3 — Modulo de Presupuesto Mensual
**Objetivo:** Crear y gestionar presupuestos mensuales con arrastre.

| Tarea | Descripcion | Criticidad |
|-------|-------------|------------|
| T11   | Pantalla de creacion de presupuesto mensual | Alta |
| T12   | Asignacion de importes por concepto en el presupuesto | Alta |
| T13   | Funcion de arrastre del mes anterior | Alta |
| T14   | Modificacion de importes en presupuesto existente | Alta |
| T15   | Agregar / quitar conceptos en presupuesto existente | Media |

---

### Fase 4 — Modulo de Carga de Gastos
**Objetivo:** Los usuarios pueden registrar gastos con vision del presupuesto.

| Tarea | Descripcion | Criticidad |
|-------|-------------|------------|
| T16   | Formulario de carga de gasto | Alta |
| T17   | Selector de concepto con visualizacion de presupuestado y gastado | Alta |
| T18   | Logica de asignacion de mes segun fecha del gasto | Alta |
| T19   | Indicador visual de superacion de presupuesto | Alta |
| T20   | Listado de gastos del mes con edicion y eliminacion | Alta |

---

### Fase 5 — Modulo de Reportes
**Objetivo:** Visualizacion de datos por cortes mensuales y por usuario.

| Tarea | Descripcion | Criticidad |
|-------|-------------|------------|
| T21   | Reporte resumen mensual (presupuestado vs real) | Alta |
| T22   | Reporte detalle por concepto en el mes | Media |
| T23   | Reporte de aporte por usuario en el mes | Alta |
| T24   | Reporte comparativo anual | Media |

---

### Fase 6 — Gestion de Usuarios (Administrador)
**Objetivo:** El administrador puede gestionar los usuarios del grupo familiar.

| Tarea | Descripcion | Criticidad |
|-------|-------------|------------|
| T25   | Listado de usuarios registrados | Media |
| T26   | Activar / desactivar usuarios | Media |
| T27   | Asignar rol administrador | Baja |

---

### Fase 7 — Calidad y Preparacion para Despliegue
**Objetivo:** Validar funcionalidad y preparar para publicacion.

| Tarea | Descripcion | Criticidad |
|-------|-------------|------------|
| T28   | Ejecutar casos de prueba definidos en 04-CasosDePrueba.md | Alta |
| T29   | Ajustes de UI / responsividad | Media |
| T30   | Configurar cadena de conexion por variable de entorno para Railway/Render | Media |
| T31   | Documentar pasos de despliegue | Baja |

---

## Estado General del Proyecto

| Fase | Descripcion                    | Estado     |
|------|-------------------------------|------------|
| 1    | Infraestructura Base           | Pendiente  |
| 2    | Modulo de Conceptos            | Pendiente  |
| 3    | Presupuesto Mensual            | Pendiente  |
| 4    | Carga de Gastos                | Pendiente  |
| 5    | Reportes                       | Pendiente  |
| 6    | Gestion de Usuarios            | Pendiente  |
| 7    | Calidad y Despliegue           | Pendiente  |

---

## Estado del Documento

| Version | Fecha      | Estado           |
|---------|------------|------------------|
| 1.0     | 2025-07-14 | Borrador inicial  |
