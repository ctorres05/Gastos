# Checklist General — SAGF

## Infraestructura Base

- [x] Proyecto Blazor Web App .NET 9 configurado y compilando
- [x] Entity Framework Core con SQLite instalado
- [x] Entidades creadas: Usuario, Concepto, Rubro, ConceptoRubro, PresupuestoMensual, PresupuestoMensualDetalle, Gasto
- [x] ApplicationDbContext configurado con todos los DbSet
- [x] Migracion inicial ejecutada correctamente
- [x] Migracion AddRubrosYConceptoRubros ejecutada correctamente
- [x] Google OAuth 2.0 configurado (requiere ClientId/ClientSecret en appsettings)
- [x] Login con Google funcional
- [x] Login con email y contrasena funcional
- [x] Registro de usuario funcional (/registro)
- [x] Cierre de sesion funcional (/auth/logout)
- [x] Verificacion de email autorizado activa (EmailsAutorizados en appsettings)

## Modulo Conceptos

- [x] Crear concepto (Ingreso / Egreso)
- [x] Editar concepto
- [x] Activar / Desactivar concepto (baja logica, toggle)
- [x] Validacion nombre duplicado
- [x] Listado con filtros por tipo y estado

## Modulo Rubros

- [x] Crear rubro
- [x] Editar rubro
- [x] Activar / Desactivar rubro (baja logica, toggle)
- [x] Validacion nombre duplicado
- [x] Listado con filtro por estado
- [x] Pantalla de asignacion de conceptos al rubro (/rubros/{Id}/conceptos)
- [x] Accion Agregar concepto a rubro
- [x] Accion Quitar concepto de rubro
- [x] Soporte para concepto en multiples rubros

## Modulo Presupuesto Mensual

- [x] Crear presupuesto para un mes/anio
- [x] Asignar importes por concepto (individual o todos activos de una vez)
- [x] Arrastrar presupuesto del mes anterior
- [x] Modificar importes en presupuesto existente
- [x] Agregar conceptos nuevos a un presupuesto existente
- [x] Quitar conceptos sin gastos asociados (boton deshabilitado si tiene gastos)
- [x] Totales de Ingresos y Egresos en tiempo real en el formulario
- [ ] Validacion de presupuesto duplicado por periodo

## Modulo Carga de Gastos

- [x] Formulario de carga con selector de concepto
- [x] Visualizacion de presupuestado, gastado y saldo al seleccionar concepto
- [x] Indicador visual de superacion de presupuesto (badge rojo)
- [x] Carga con fecha pasada (campo fecha con max = hoy, no permite fechas futuras)
- [x] Asignacion automatica al presupuesto del mes segun fecha
- [x] Advertencia si no existe presupuesto para el mes de la fecha ingresada
- [x] Edicion de gasto existente (indicador excluye el gasto propio)
- [x] Eliminacion de gasto con confirmacion y recalculo de totales
- [x] Listado de gastos filtrable por mes y anio

## Modulo Reportes

- [x] Reporte resumen mensual (presupuestado vs real, diferencia, porcentaje, separado por Ingresos/Egresos)
- [x] Reporte detalle de gastos por concepto en el mes
- [x] Filtro por rubro en Detalle por Concepto (acota el selector de conceptos)
- [x] Soporte de query string en Detalle por Concepto (?rubroId, ?mes, ?anio)
- [x] Reporte de aporte por usuario (tarjetas por usuario, grafico Chart.js, desglose por concepto)
- [x] Reporte comparativo anual mes a mes (con columnas de balance y desvio)
- [x] Reporte resumen por rubro (totales agrupados por rubro, fila SIN RUBRO)
- [x] Drill-down desde Resumen por Rubro hacia Detalle por Concepto

## Gestion de Usuarios

- [ ] Listado de usuarios
- [ ] Activar / desactivar usuario
- [ ] Asignar rol administrador

## Calidad

- [ ] Todos los casos de prueba de TP-001 a TP-064 ejecutados
- [x] Sin errores de compilacion
- [ ] Validaciones de formulario activas en todos los formularios
- [ ] Responsividad verificada en Chrome, Edge y Firefox

## Despliegue

- [ ] Cadena de conexion SQLite por variable de entorno
- [ ] Publicacion probada en entorno local (dotnet publish)
- [ ] Despliegue en Railway o Render verificado
- [ ] Migraciones ejecutadas en el entorno de produccion

---

## Estado del Documento

| Version | Fecha      | Estado           |
|---------|------------|------------------|
| 1.0     | 2025-07-14 | Borrador inicial  |
| 1.1     | 2026-06-04 | Modulo Rubros y Reporte por Rubro incorporados |
