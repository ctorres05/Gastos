# Casos de Prueba — SAGF

## Modulo: Autenticacion (CU-01)

| ID     | Descripcion                                      | Entrada                                      | Resultado Esperado                                      |
|--------|--------------------------------------------------|----------------------------------------------|---------------------------------------------------------|
| TP-001 | Login con Google exitoso                         | Email registrado y activo en el sistema       | Redirige al Dashboard                                   |
| TP-002 | Login con email no registrado                    | Email valido de Google pero no registrado     | Mensaje: "Su cuenta no esta registrada"                 |
| TP-003 | Login con usuario inactivo                       | Email registrado pero Activo = false          | Mensaje de acceso denegado                              |

---

## Modulo: Gestion de Conceptos (CU-02)

| ID     | Descripcion                                      | Entrada                                      | Resultado Esperado                                      |
|--------|--------------------------------------------------|----------------------------------------------|---------------------------------------------------------|
| TP-010 | Crear concepto de egreso correctamente           | Nombre: "Supermercado", Tipo: Egreso          | Concepto guardado y visible en la lista                 |
| TP-011 | Crear concepto de ingreso correctamente          | Nombre: "Sueldo", Tipo: Ingreso               | Concepto guardado y visible en la lista                 |
| TP-012 | Crear concepto con nombre duplicado              | Nombre: "Sueldo" (ya existe)                  | Error: "Ya existe un concepto con ese nombre"           |
| TP-013 | Desactivar concepto sin gastos asociados         | Concepto activo sin gastos                    | Concepto desactivado, no aparece en listas de carga     |
| TP-014 | Desactivar concepto con gastos asociados         | Concepto activo con gastos registrados        | Concepto desactivado, gastos existentes se conservan    |
| TP-015 | Crear concepto sin nombre                        | Nombre vacio                                  | Error de validacion: campo requerido                    |

---

## Modulo: Presupuesto Mensual (CU-03 / CU-04)

| ID     | Descripcion                                      | Entrada                                      | Resultado Esperado                                      |
|--------|--------------------------------------------------|----------------------------------------------|---------------------------------------------------------|
| TP-020 | Crear presupuesto para mes nuevo                 | Mes: 08, Anio: 2025, conceptos con montos    | Presupuesto guardado correctamente                      |
| TP-021 | Intentar crear presupuesto duplicado             | Mes: 08, Anio: 2025 (ya existe)              | Error: "Ya existe un presupuesto para ese periodo"      |
| TP-022 | Arrastrar presupuesto del mes anterior           | Existe presupuesto en 07/2025                 | Se copian conceptos y montos de 07/2025 a 08/2025       |
| TP-023 | Arrastrar sin mes anterior disponible            | No existe presupuesto previo                  | Mensaje: "No hay presupuesto anterior disponible"       |
| TP-024 | Modificar importe de concepto en mes activo      | Cambio de importe en concepto existente       | Importe actualizado, reportes reflejan el nuevo valor   |
| TP-025 | Agregar concepto nuevo a presupuesto existente   | Concepto activo no incluido en el mes         | Concepto agregado con su importe presupuestado          |

---

## Modulo: Carga de Gastos (CU-05 / CU-06)

| ID     | Descripcion                                      | Entrada                                      | Resultado Esperado                                      |
|--------|--------------------------------------------------|----------------------------------------------|---------------------------------------------------------|
| TP-030 | Cargar gasto con fecha del dia actual            | Concepto, importe, fecha hoy                 | Gasto guardado en el mes actual                         |
| TP-031 | Cargar gasto con fecha del mes anterior          | Concepto, importe, fecha mes anterior        | Gasto guardado en el presupuesto del mes anterior       |
| TP-032 | Cargar gasto que supera el presupuesto           | Importe mayor al presupuestado del concepto  | Advertencia visual, permite continuar y guarda el gasto |
| TP-033 | Cargar gasto sin concepto seleccionado           | Campos incompletos                           | Error de validacion: concepto requerido                 |
| TP-034 | Cargar gasto sin importe                         | Importe vacio o cero                         | Error de validacion: importe requerido y mayor a cero   |
| TP-035 | Cargar gasto con fecha de mes sin presupuesto    | Fecha de un mes sin presupuesto creado       | Advertencia: "No existe presupuesto para ese periodo"   |
| TP-036 | Verificar indicador presupuesto al cargar gasto  | Concepto con presupuesto $5000, gastado $3000| Muestra: Presupuestado $5000 / Gastado $3000 / Saldo $2000 |
| TP-037 | Editar importe de un gasto existente             | Cambio de $500 a $750 en gasto existente     | Gasto actualizado, totales del mes recalculados         |
| TP-038 | Eliminar un gasto                                | Gasto existente seleccionado                 | Gasto eliminado, totales del mes recalculados           |
| TP-039 | Cargar dos gastos de ingreso en el mismo mes     | Dos registros de "Sueldo" en el mismo mes    | Ambos registros guardados y sumados en reportes         |

---

## Modulo: Reportes (CU-07 / CU-08 / CU-09)

| ID     | Descripcion                                      | Entrada                                      | Resultado Esperado                                      |
|--------|--------------------------------------------------|----------------------------------------------|---------------------------------------------------------|
| TP-040 | Reporte resumen mensual con datos                | Mes con presupuesto y gastos cargados        | Tabla con presupuestado, real, diferencia y porcentaje  |
| TP-041 | Reporte mensual sin gastos en el mes             | Mes con presupuesto pero sin gastos          | Muestra conceptos con real = $0 y diferencia = presupuesto |
| TP-042 | Reporte mensual sin presupuesto creado           | Mes sin presupuesto ni gastos                | Mensaje: "No existe presupuesto para el periodo seleccionado" |
| TP-043 | Reporte de aporte por usuario en el mes          | Mes con gastos de multiples usuarios         | Tabla con total por usuario y desglose por concepto     |
| TP-044 | Reporte de aporte con un solo usuario            | Mes con gastos de un solo usuario            | El 100% del aporte es de ese usuario                    |
| TP-045 | Reporte comparativo anual completo               | Anio con 12 meses con datos                  | Tabla mensual con presupuestado vs real por cada mes    |
| TP-046 | Reporte comparativo anual parcial                | Anio con solo 3 meses con datos              | Solo muestra los meses con informacion disponible       |

---

## Modulo: Gestion de Rubros (CU-13 / CU-14)

| ID     | Descripcion                                              | Entrada                                          | Resultado Esperado                                              |
|--------|----------------------------------------------------------|--------------------------------------------------|-----------------------------------------------------------------|
| TP-050 | Crear rubro correctamente                                | Nombre: "Servicios Fijos", Descripcion opcional  | Rubro guardado y visible en el listado                          |
| TP-051 | Crear rubro con nombre duplicado                         | Nombre: "Servicios Fijos" (ya existe)             | Error: "Ya existe un rubro con ese nombre"                     |
| TP-052 | Crear rubro sin nombre                                   | Nombre vacio                                     | Error de validacion: campo requerido                            |
| TP-053 | Editar nombre de rubro existente                         | Cambio de nombre a "Gastos Fijos"                | Rubro actualizado en listado y en reportes                      |
| TP-054 | Desactivar rubro activo                                  | Rubro activo con conceptos asignados             | Rubro desactivado; no aparece en reportes pero asignaciones se conservan |
| TP-055 | Activar rubro inactivo                                   | Rubro inactivo                                   | Rubro vuelve a aparecer en el reporte por rubro                 |
| TP-056 | Agregar concepto a rubro                                 | Concepto no asignado al rubro                    | Concepto marcado como "Asignado"; boton cambia a "Quitar"      |
| TP-057 | Quitar concepto de rubro                                 | Concepto asignado al rubro                       | Concepto queda sin asignacion; boton cambia a "Agregar"        |
| TP-058 | Concepto asignado a multiples rubros                     | Mismo concepto asignado a Rubro A y Rubro B      | El concepto aparece en los totales de ambos rubros en el reporte |

---

## Modulo: Reporte Resumen por Rubro (CU-15)

| ID     | Descripcion                                              | Entrada                                          | Resultado Esperado                                              |
|--------|----------------------------------------------------------|--------------------------------------------------|-----------------------------------------------------------------|
| TP-060 | Reporte por rubro con rubros configurados                | Mes con gastos y conceptos asignados a rubros    | Tabla con totales agrupados por rubro                           |
| TP-061 | Reporte por rubro con conceptos sin rubro                | Conceptos activos sin asignar a ningun rubro     | Fila "SIN RUBRO" con sus totales                               |
| TP-062 | Drill-down desde rubro al detalle de concepto            | Click en nombre de rubro en el reporte           | Navega a Detalle por Concepto con rubro, mes y anio pre-seleccionados |
| TP-063 | Filtro de concepto por rubro en Detalle por Concepto     | Seleccion de rubro en el selector de Detalle     | El dropdown de conceptos muestra solo los asignados a ese rubro |
| TP-064 | Reporte por rubro sin presupuesto en el periodo          | Mes sin presupuesto creado                       | Mensaje: "No hay presupuesto cargado para [mes] [anio]"        |

---

## Criterios de Aceptacion Generales

- Todas las pantallas deben ser responsivas y funcionales en Chrome, Edge y Firefox.
- Los totales en reportes deben coincidir exactamente con la suma de los gastos registrados.
- Un gasto con fecha de mes anterior debe aparecer en el reporte de ese mes, no del mes de carga.
- Los campos requeridos deben mostrar mensajes de validacion claros antes de guardar.
- La autenticacion con Google debe completarse en menos de 5 segundos en condiciones normales.

- Todas las pantallas deben ser responsivas y funcionales en Chrome, Edge y Firefox.
- Los totales en reportes deben coincidir exactamente con la suma de los gastos registrados.
- Un gasto con fecha de mes anterior debe aparecer en el reporte de ese mes, no del mes de carga.
- Los campos requeridos deben mostrar mensajes de validacion claros antes de guardar.
- La autenticacion con Google debe completarse en menos de 5 segundos en condiciones normales.

---

## Estado del Documento

| Version | Fecha      | Estado           |
|---------|------------|------------------|
| 1.0     | 2025-07-14 | Borrador inicial  |
| 1.1     | 2026-06-04 | TP-050 a TP-064 incorporados para Rubros y Reporte por Rubro |
