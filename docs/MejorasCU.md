# Plan de Mejoras — CASOS_DE_USO.md (SAGF)

**Versión:** 1.0  
**Fecha:** 2026-07-02  
**Origen:** Revisión del documento `CASOS_DE_USO.md` v1.0 del 2026-06-09

---

## 1. Resumen Ejecutivo

Durante la revisión del documento `CASOS_DE_USO.md` se identificaron 8 oportunidades de mejora: 2 inconsistencias estructurales, 2 problemas de calidad (uno de seguridad y un bug documentado como flujo alternativo), 3 casos de uso no documentados, y 3 mejoras de claridad en flujos existentes. Este documento presenta el plan de acción detallado para abordar cada punto.

---

## 2. Inconsistencias Detectadas

| ID | Tipo | Descripción | Lugar | Prioridad |
|---|---|---|---|---|
| I-01 | Orden | CU-19 aparece en el índice entre CU-18 y CU-20 (Módulo Administración), pero en el cuerpo del documento está después de CU-24, al final del todo. | Índice vs. cuerpo | Baja |
| I-02 | Bug documentado como FA | CU-06 A1: si el RubroId no existe, la pantalla se queda en "Cargando..." indefinidamente. Esto es un bug, no un flujo alternativo. | Línea 180 | Alta |

---

## 3. Problemas de Calidad

| ID | Tipo | Descripción | Lugar | Prioridad |
|---|---|---|---|---|
| C-01 | Seguridad | CU-19 A2: "No hay restricción técnica implementada para que un usuario se desactive a sí mismo". Cualquier usuario puede desactivar a cualquier otro (incluyéndose). | Línea 624 | Alta |
| C-02 | Claridad | CU-03: Los pasos 7-11 del flujo principal describen la creación automática de cuenta si no existe, pero esto debería ser un flujo alternativo etiquetado, no parte del flujo principal. | Líneas 107–111 | Media |
| C-03 | Precisión | CU-23: Se menciona que el sistema "sugiere (no obliga)" cambiar el estado a Completado, pero no se describe el mecanismo (modal, toast, tooltip). | Línea 572 | Baja |
| C-04 | Validación incompleta | CU-10: El campo Descripción indica "máx. 500 caracteres" (línea 288), pero no hay validación de esta regla en los flujos alternativos ni en el flujo principal. | Línea 288 | Media |
| C-05 | Actor ambiguo | CU-19: El actor es "Usuario Autenticado", pero la funcionalidad es de administración. Si cualquier usuario autenticado puede desactivar a otros, debe aclararse intencionalmente. Si no, el actor debería ser "Administrador". | Línea 613 | Media |

---

## 4. Casos de Uso Faltantes (a verificar contra la app)

| ID | CU Propuesto | Módulo | Justificación |
|---|---|---|---|
| F-01 | Cambio de contraseña | Autenticación | Funcionalidad estándar de ASP.NET Identity presente en casi toda app con auth local. |
| F-02 | Recuperación de contraseña | Autenticación | Idem. Si hay login local, debe haber recovery (aunque esté deshabilitado, debería documentarse). |
| F-03 | Gestión de EmailsAutorizados | Administración | Si existe una lista blanca configurable, debería haber un CU para administrarla desde la UI (o documentar que solo se hace por config). |
| F-04 | Editar perfil de usuario | Autenticación | Cambiar nombre, etc. |

> **Nota:** Estos CUs deben verificarse contra el código fuente; si no existen como funcionalidad, no corresponde agregarlos al documento. Si existen, deben documentarse.

---

## 5. Acciones Recomendadas

| ID | Acción | Responsable sugerido | Estimación |
|---|---|---|---|
| I-01 | Mover la sección de CU-19 (Administración) al lugar que le corresponde en el cuerpo del documento, entre Reportes y Presupuesto Personal, o bien reordenar el índice para que refleje el orden real del cuerpo. | Documentador | 15 min |
| I-02 | Evaluar si el bug de "Cargando..." infinito debe corregirse en código; mientras tanto, documentar como **bug conocido** en lugar de flujo alternativo. | Desarrollador + Documentador | 30 min |
| C-01 | Implementar restricción: un usuario no puede desactivarse a sí mismo. Evaluar si se necesita un rol de administrador explícito. | Desarrollador | 2–4 h |
| C-02 | Promover los pasos 7-11 de CU-03 a un flujo alternativo etiquetado (ej. "A1: Primera vez con Google — creación automática de cuenta"). | Documentador | 15 min |
| C-03 | Definir e implementar el mecanismo de sugerencia de estado "Completado" y documentarlo. | Desarrollador + Documentador | 1 h |
| C-04 | Agregar validación de 500 caracteres en Descripción en CU-10 y documentarlo en flujos alternativos. | Desarrollador + Documentador | 30 min |
| C-05 | Definir si el CU-19 requiere rol de Administrador o cualquier autenticado. Actualizar actor y, si corresponde, agregar autorización por rol. | Analista / Product Owner | Decisión |

---

## 6. Priorización Sugerida

| Orden | ID | Motivo |
|---|---|---|
| 1 | C-01 | Riesgo de seguridad: un usuario puede auto-desactivarse y quedar bloqueado. |
| 2 | I-02 | Bug real disfrazado de flujo alternativo. |
| 3 | C-05 | Define el modelo de autorización del módulo. |
| 4 | C-02 / C-04 | Mejoras de claridad y completitud. |
| 5 | C-03 | Bajo impacto, mejora menor. |
| 6 | I-01 | Cosmético, sin impacto funcional. |

---

*Documento generado a partir de la revisión de CASOS_DE_USO.md v1.0.*
