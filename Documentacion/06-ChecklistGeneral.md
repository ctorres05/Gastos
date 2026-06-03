# Checklist General — SAGF

## Infraestructura Base

- [ ] Proyecto Blazor Web App .NET 10 configurado y compilando
- [ ] Entity Framework Core con SQLite instalado
- [ ] Entidades creadas: Usuario, Concepto, PresupuestoMensual, PresupuestoMensualDetalle, Gasto
- [ ] ApplicationDbContext configurado con todos los DbSet
- [ ] Migracion inicial ejecutada correctamente
- [ ] Google OAuth 2.0 configurado
- [ ] Login con Google funcional
- [ ] Verificacion de usuario registrado en el sistema activa

## Modulo Conceptos

- [ ] Crear concepto (Ingreso / Egreso)
- [ ] Editar concepto
- [ ] Desactivar concepto (baja logica)
- [ ] Validacion nombre duplicado
- [ ] Listado con filtros por tipo y estado

## Modulo Presupuesto Mensual

- [ ] Crear presupuesto para un mes/anio
- [ ] Asignar importes por concepto
- [ ] Arrastrar presupuesto del mes anterior
- [ ] Modificar importes en presupuesto existente
- [ ] Agregar conceptos nuevos a un presupuesto existente
- [ ] Validacion de presupuesto duplicado por periodo

## Modulo Carga de Gastos

- [ ] Formulario de carga con selector de concepto
- [ ] Visualizacion de presupuestado y gastado al seleccionar concepto
- [ ] Indicador visual de superacion de presupuesto
- [ ] Carga con fecha pasada (mismo mes o mes anterior)
- [ ] Asignacion automatica al presupuesto del mes segun fecha
- [ ] Edicion de gasto existente
- [ ] Eliminacion de gasto con recalculo de totales
- [ ] Listado de gastos del mes filtrable

## Modulo Reportes

- [ ] Reporte resumen mensual (presupuestado vs real, diferencia, porcentaje)
- [ ] Reporte detalle de gastos por concepto en el mes
- [ ] Reporte de aporte por usuario (por concepto y total)
- [ ] Reporte comparativo anual mes a mes

## Gestion de Usuarios (Admin)

- [ ] Listado de usuarios
- [ ] Activar / desactivar usuario
- [ ] Asignar rol administrador

## Calidad

- [ ] Todos los casos de prueba de TP-001 a TP-046 ejecutados
- [ ] Sin errores de compilacion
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
