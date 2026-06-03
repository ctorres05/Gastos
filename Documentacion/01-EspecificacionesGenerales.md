# Especificaciones Generales — Sistema de Administracion de Gastos Familiares (SAGF)

## Informacion del Proyecto

| Campo            | Detalle                                      |
|------------------|----------------------------------------------|
| Nombre           | SAGF - Sistema de Administracion de Gastos Familiares |
| Tecnologia       | Blazor Web App - .NET 10                     |
| Base de Datos    | SQLite (Entity Framework Core)               |
| Autenticacion    | Google OAuth 2.0 + registro por email        |
| Despliegue       | Local + hosting gratuito (Railway / Render)  |
| Version          | 1.0.0                                        |

---

## Descripcion General

SAGF es una aplicacion web desarrollada en Blazor .NET 10 que permite a un grupo familiar gestionar su presupuesto mensual de forma colaborativa. Todos los usuarios del grupo comparten un unico presupuesto familiar. Cada usuario puede registrar gastos e ingresos asociados a conceptos predefinidos, y visualizar reportes comparativos por mes y por usuario.

---

## Modulos Funcionales

### Modulo 1 — Autenticacion y Usuarios
- El acceso a la aplicacion requiere registro previo con correo electronico.
- Se priorizara el ingreso mediante cuenta de Google (Google OAuth 2.0).
- Todos los usuarios autenticados pertenecen al mismo grupo familiar compartido.
- Un usuario administrador puede gestionar los usuarios del grupo.

### Modulo 2 — Conceptos del Presupuesto
- Existe una lista global de conceptos compartida por todos los usuarios.
- Cada concepto tiene un tipo:
  - **Ingreso**: suma al presupuesto (ej: sueldo, bono).
  - **Egreso**: resta al presupuesto (ej: alquiler, supermercado).
- Los conceptos pueden activarse o desactivarse sin eliminarse.
- Solo el administrador puede crear, editar o desactivar conceptos.

### Modulo 3 — Presupuesto Mensual
- Cada mes tiene un presupuesto propio compuesto por conceptos con montos asignados.
- El presupuesto puede modificarse en cualquier momento del mes.
- Funcion de arrastre: copia los conceptos y sus montos presupuestados del mes anterior al mes nuevo (sin copiar gastos reales).
- El arrastre es editable antes de confirmar.
- No existe cierre formal del mes; los datos permanecen abiertos para edicion historica.

### Modulo 4 — Carga de Gastos
- Un gasto se asocia a un concepto del presupuesto del mes correspondiente.
- Datos requeridos por gasto:
  - Importe
  - Fecha (puede ser fecha pasada, inclusive de meses anteriores)
  - Concepto relacionado
  - Usuario que registra el gasto
  - Descripcion opcional
- Al momento de cargar un gasto, se muestra el monto presupuestado del concepto y el total ya gastado, indicando si esta por encima o por debajo del presupuesto.
- Los conceptos de tipo Ingreso tambien admiten multiples registros en el mes (ej: dos quincenas de sueldo).

### Modulo 5 — Reportes
- Todos los reportes se visualizan por corte mensual (mes/anio seleccionable).
- Reportes disponibles:
  1. **Resumen mensual**: presupuestado vs real por concepto, con diferencia y porcentaje de ejecucion.
  2. **Detalle por concepto**: lista de gastos del concepto en el mes seleccionado.
  3. **Aporte por usuario**: cuanto registro cada usuario en el mes, por concepto y total.
  4. **Comparativo anual**: evolucion mensual del presupuesto vs gasto real a lo largo del anio.

---

## Reglas de Negocio

| ID   | Regla |
|------|-------|
| RN01 | Un gasto sin fecha explicita toma la fecha del dia de carga. |
| RN02 | Un gasto puede registrarse con fecha de un mes anterior al actual. |
| RN03 | El mes del gasto se determina por la fecha del gasto, no por la fecha de carga. |
| RN04 | El arrastre de presupuesto copia conceptos y montos, nunca gastos reales. |
| RN05 | No se puede eliminar un concepto que tenga gastos asociados; solo desactivarlo. |
| RN06 | Solo el administrador gestiona conceptos y usuarios. |
| RN07 | Todos los usuarios ven el mismo presupuesto familiar compartido. |
| RN08 | Los reportes muestran datos historicos sin restriccion de edicion posterior. |

---

## Restricciones Tecnicas

- La aplicacion debe funcionar en navegadores modernos (Chrome, Edge, Firefox).
- La base de datos SQLite debe ser facilmente portable para migracion futura a otro motor.
- El despliegue inicial es en entorno local; debe estar preparada para publicacion en Railway o Render sin cambios de arquitectura.
- Se utilizara Entity Framework Core con migraciones para el esquema de base de datos.

---

## Estado del Documento

| Version | Fecha      | Estado    |
|---------|------------|-----------|
| 1.0     | 2025-07-14 | Borrador inicial |
