# Casos de Uso — SAGF

## Actores

| Actor   | Descripcion                                                                        |
|---------|------------------------------------------------------------------------------------|
| Usuario | Miembro del grupo familiar autenticado. Carga gastos y consulta reportes.          |
| Sistema | Automatizaciones internas (arrastre de presupuesto, calculo de saldos, creacion automatica de usuario OAuth). |

> Nota: No existe distincion de rol Administrador en el sistema actual. Todas las funciones estan disponibles para cualquier usuario autenticado.

---

## CU-01 — Registro de Usuario

**Actor:** Usuario (no autenticado)
**Precondicion:** El usuario no tiene cuenta. Su email figura en la lista `EmailsAutorizados` de configuracion (o dicha lista esta vacia).
**Ruta:** `/registro`

**Flujo principal:**
1. El usuario accede a `/registro` desde el link de la pantalla de login.
2. Ingresa: Nombre completo, Email, Contrasena, Confirmar contrasena.
3. El sistema valida que todos los campos obligatorios esten completos.
4. El sistema valida que las contrasenas coincidan.
5. El sistema verifica que el email este en la lista de autorizados (si la lista esta configurada).
6. El sistema crea el usuario con `Activo = true`.
7. El sistema inicia sesion automaticamente y redirige al inicio.

**Flujo alternativo A — Email no autorizado:**
- En el paso 5, el sistema muestra: "Este email no esta autorizado para registrarse en la aplicacion."

**Flujo alternativo B — Error de Identity (contrasena debil, email duplicado, etc.):**
- En el paso 6, el sistema muestra la lista de errores devueltos por ASP.NET Identity.

---

## CU-02 — Inicio de Sesion

**Actor:** Usuario (no autenticado)
**Precondicion:** El usuario no esta autenticado.
**Ruta:** `/login`

**Flujo principal A — Login con email y contrasena:**
1. El usuario accede a la pantalla de login.
2. Ingresa email y contrasena y hace click en "Ingresar".
3. El sistema verifica que el email este en la lista de autorizados.
4. El sistema valida las credenciales contra ASP.NET Identity.
5. Si son correctas, inicia sesion y redirige al inicio (o a `returnUrl`).

**Flujo alternativo A1 — Email no autorizado:**
- En el paso 3, redirige a `/login?error=Email no autorizado para acceder a esta aplicacion.`

**Flujo alternativo A2 — Credenciales incorrectas:**
- En el paso 4, redirige a `/login?error=Credenciales incorrectas.`

**Flujo principal B — Login con Google OAuth:**
1. El usuario hace click en "Ingresar con Google".
2. El sistema redirige a Google OAuth (`/auth/google-login`).
3. Google autentica y devuelve email y nombre del usuario.
4. El sistema verifica que el email este en la lista de autorizados.
5. Si el usuario ya existe con login de Google vinculado, inicia sesion directamente.
6. Si el usuario no existe, el sistema lo crea automaticamente con los datos de Google (`Activo = true`), vincula el login externo e inicia sesion.
7. El sistema redirige al inicio.

**Flujo alternativo B1 — Error en callback de Google:**
- Si Google no devuelve informacion valida, redirige a `/login?error=Error al autenticar con Google.`

**Flujo alternativo B2 — Email de Google no autorizado:**
- En el paso 4, redirige a `/login?error=Tu cuenta de Google no esta autorizada para acceder a esta aplicacion.`

---

## CU-03 — Cierre de Sesion

**Actor:** Usuario autenticado
**Precondicion:** El usuario esta autenticado.

**Flujo principal:**
1. El usuario hace click en "Cerrar sesion" en el menu de navegacion.
2. El sistema llama a `POST /auth/logout` o `GET /auth/logout`.
3. El sistema destruye la cookie de sesion.
4. El sistema redirige a `/login`.

---

## CU-04 — Gestion de Conceptos

**Actor:** Usuario autenticado
**Precondicion:** El usuario esta autenticado.
**Ruta:** `/conceptos`

**Flujo principal — Crear concepto:**
1. El usuario accede a la seccion Conceptos.
2. Selecciona "+ Nuevo Concepto" (ruta `/conceptos/nuevo`).
3. Ingresa: Nombre (obligatorio, max 150 caracteres), Tipo (Ingreso/Egreso, por defecto Egreso), Descripcion (opcional, max 500 caracteres).
4. El sistema valida que el nombre no este duplicado (case-insensitive).
5. El sistema guarda el concepto con `Activo = true` y redirige al listado.
6. La asignacion de rubros se realiza posteriormente desde la gestion de rubros (CU-14).

**Flujo alternativo — Nombre duplicado:**
- En el paso 4, el sistema muestra: "Ya existe un concepto con ese nombre."

**Flujo principal — Editar concepto:**
1. El usuario selecciona "Editar" en un concepto del listado (ruta `/conceptos/editar/{Id}`).
2. Modifica Nombre, Tipo o Descripcion.
3. Puede agregar o quitar rubros asociados al concepto mediante un selector multiple con los rubros activos disponibles.
4. El sistema valida nombre duplicado excluyendo el concepto actual.
5. El sistema guarda los campos del concepto y actualiza las asignaciones de rubro seleccionadas.
6. El sistema redirige al listado.

**Flujo alternativo — Sin rubros activos configurados:**
- En el paso 3, si no existe ningun rubro activo, el selector de rubros no se muestra o aparece vacio.

**Flujo principal — Activar / Desactivar concepto:**
1. El usuario selecciona "Desactivar" en un concepto activo (o "Activar" en uno inactivo).
2. El sistema cambia el estado `Activo` (baja logica, sin eliminacion fisica).
3. El sistema muestra mensaje de confirmacion en el listado.

**Flujo principal — Filtrar listado:**
1. El usuario selecciona filtros de Tipo (Todos / Ingreso / Egreso), Estado (Todos / Solo activos / Solo inactivos) y Rubro (Todos / un rubro especifico).
2. Hace click en "Filtrar".
3. El sistema muestra los conceptos que coincidan con los tres filtros aplicados.
4. Si se filtra por un rubro, solo se muestran los conceptos asignados a ese rubro.

---

## CU-05 — Creacion del Presupuesto Mensual

**Actor:** Usuario autenticado
**Precondicion:** No existe presupuesto para el mes/anio seleccionado.
**Ruta:** `/presupuestos/nuevo`

**Flujo principal — Nuevo presupuesto manual:**
1. El usuario accede a Presupuesto Mensual y selecciona "+ Nuevo Presupuesto".
2. Selecciona mes y anio (rango: anio anterior al anio siguiente).
3. Agrega conceptos uno por uno desde el selector (solo conceptos activos) o selecciona "-- TODOS --" para agregar todos los activos de una vez.
4. Ingresa el importe presupuestado para cada concepto.
5. Opcionalmente ingresa una Observacion.
6. El sistema muestra totales de Ingresos y Egresos en tiempo real.
7. El usuario hace click en "Guardar Presupuesto".
8. El sistema guarda el presupuesto mensual y redirige al listado.

**Flujo principal — Arrastre del mes anterior:**
1. En la pantalla de nuevo presupuesto, el usuario hace click en "Arrastrar del mes anterior".
2. El sistema busca el presupuesto del mes inmediatamente anterior al seleccionado.
3. El sistema precarga los conceptos y montos de ese presupuesto anterior.
4. El usuario puede modificar los montos, agregar o quitar conceptos.
5. El usuario guarda el presupuesto.

**Flujo alternativo — No existe mes anterior:**
- En el paso 2, el sistema muestra: "No existe presupuesto del mes anterior para arrastrar." y permanece en el formulario vacio.

---

## CU-06 — Modificacion del Presupuesto Mensual

**Actor:** Usuario autenticado
**Precondicion:** Existe un presupuesto para el periodo seleccionado.
**Ruta:** `/presupuestos/editar/{Id}`

**Flujo principal:**
1. El usuario selecciona "Editar" en un presupuesto del listado.
2. Modifica el importe de uno o mas conceptos.
3. Puede agregar conceptos activos que aun no esten en el presupuesto.
4. Puede quitar conceptos que no tengan gastos asociados (el boton "X" se deshabilita si el concepto tiene gastos).
5. El sistema guarda los cambios.

---

## CU-07 — Carga de un Gasto

**Actor:** Usuario autenticado
**Precondicion:** El usuario esta autenticado.
**Ruta:** `/gastos/nuevo`

**Flujo principal:**
1. El usuario accede a "Cargar Gasto".
2. Selecciona un concepto activo de la lista.
3. El sistema muestra automaticamente: importe presupuestado, total ya gastado en el mes y saldo disponible para ese concepto.
4. Si el total gastado ya supera el presupuestado, el sistema muestra un badge "Supera el presupuesto".
5. El usuario ingresa: Importe (obligatorio), Fecha (por defecto hoy, no permite fechas futuras), Descripcion (opcional).
6. Al cambiar la fecha, el sistema verifica si existe presupuesto para ese mes/anio y actualiza el indicador.
7. El usuario hace click en "Guardar".
8. El sistema guarda el gasto asociado al usuario autenticado y al presupuesto del mes de la fecha ingresada.
9. El sistema redirige al listado de gastos del mes correspondiente.

**Flujo alternativo A — Fecha en mes sin presupuesto:**
- En el paso 6, el sistema muestra una advertencia: "No existe presupuesto para [mes año]. Podra guardar el gasto pero no tendra presupuesto asociado." El usuario puede continuar y guardar igualmente.

**Flujo alternativo B — Supera el presupuesto:**
- En el paso 4, el sistema muestra el badge visual "Supera el presupuesto" y colorea en rojo el total gastado, pero permite continuar con la carga sin bloquear.

**Flujo alternativo C — Concepto sin importe en el presupuesto:**
- En el paso 3, si el concepto existe pero no tiene importe presupuestado para el periodo, el sistema muestra: "Este concepto no tiene importe presupuestado para el periodo seleccionado."

---

## CU-08 — Edicion y Eliminacion de un Gasto

**Actor:** Usuario autenticado
**Precondicion:** El gasto existe en el sistema.
**Ruta:** `/gastos/editar/{Id}`

**Flujo principal — Edicion:**
1. El usuario selecciona "Editar" en un gasto del listado.
2. Modifica concepto, importe, fecha o descripcion.
3. El indicador de presupuesto se actualiza excluyendo el importe actual del gasto (para no contarse doble).
4. El sistema guarda los cambios y redirige al listado.

**Flujo principal — Eliminacion:**
1. El usuario hace click en "Eliminar" en un gasto del listado.
2. El sistema muestra un dialogo de confirmacion.
3. El usuario confirma.
4. El sistema elimina el gasto y recalcula los totales del periodo.

---

## CU-09 — Reporte Resumen Mensual

**Actor:** Usuario autenticado
**Precondicion:** El usuario esta autenticado.
**Ruta:** `/reportes/resumen-mensual`

**Flujo principal:**
1. El usuario selecciona mes y anio y hace click en "Ver Resumen".
2. El sistema muestra dos secciones separadas (Ingresos y Egresos), con una tabla por cada una.
3. Por cada concepto se muestra: Presupuestado, Real (gastado), Diferencia y barra de porcentaje de ejecucion.
4. Cada seccion incluye una fila de totales.

**Flujo alternativo — Sin presupuesto para el periodo:**
- El sistema muestra: "No hay presupuesto cargado para [mes] [anio]."

---

## CU-10 — Reporte Detalle por Concepto

**Actor:** Usuario autenticado
**Precondicion:** El usuario esta autenticado.
**Ruta:** `/reportes/detalle-concepto`

**Flujo principal:**
1. El usuario selecciona mes y anio.
2. Opcionalmente selecciona un rubro para acotar el listado de conceptos disponibles.
3. Selecciona un concepto y hace click en "Ver Detalle".
4. El sistema muestra el listado de gastos individuales de ese concepto en el periodo, con fecha, importe, usuario y descripcion.
5. El sistema muestra el total gastado y el importe presupuestado para ese concepto en el mes.

**Flujo alternativo — Sin gastos:**
- El sistema muestra: "No hay gastos para el concepto seleccionado en [mes] [anio]."

**Flujo alternativo — Llegada por drill-down desde Resumen por Rubro:**
- El rubro, mes y anio vienen pre-seleccionados via query string (`?rubroId=X&mes=M&anio=A`).
- El selector de conceptos muestra solo los del rubro seleccionado.

---

## CU-11 — Reporte de Aporte por Usuario

**Actor:** Usuario autenticado
**Precondicion:** El usuario esta autenticado.
**Ruta:** `/reportes/aporte-usuario`

**Flujo principal:**
1. El usuario selecciona mes y anio y hace click en "Ver Aportes".
2. El sistema muestra un grafico de barras (Chart.js) comparando Ingresos vs Egresos por usuario.
3. Por cada usuario se muestra una tarjeta con: total de ingresos registrados, total de egresos registrados, resultado neto y cantidad de movimientos.
4. Cada tarjeta incluye el desglose de movimientos por concepto.

**Flujo alternativo — Sin movimientos en el periodo:**
- El sistema muestra: "No hay movimientos registrados en [mes] [anio]."

---

## CU-12 — Reporte Comparativo Anual

**Actor:** Usuario autenticado
**Precondicion:** El usuario esta autenticado.
**Ruta:** `/reportes/comparativo-anual`

**Flujo principal:**
1. El usuario selecciona el anio y hace click en "Ver Comparativo".
2. El sistema muestra una tabla con los 12 meses del anio.
3. Por cada mes con datos se muestran: Ingresos Presupuestados, Ingresos Reales, Egresos Presupuestados, Egresos Reales, Balance Presupuestado, Balance Real y Desvio (diferencia entre Balance Real y Presupuestado).
4. Los meses sin presupuesto se muestran con la leyenda "Sin presupuesto".

**Flujo alternativo — Anio sin ningun mes con datos:**
- El sistema muestra: "No hay presupuestos cargados para el anio [anio]."

---

## CU-13 — Gestion de Rubros

**Actor:** Usuario autenticado
**Precondicion:** El usuario esta autenticado.
**Ruta:** `/rubros`

**Flujo principal — Crear rubro:**
1. El usuario accede a Rubros y selecciona "+ Nuevo Rubro" (ruta `/rubros/nuevo`).
2. Ingresa Nombre (obligatorio, max 150 caracteres) y Descripcion (opcional, max 500 caracteres).
3. El sistema valida que el nombre no este duplicado (case-insensitive).
4. El sistema guarda el rubro con `Activo = true` y redirige al listado.

**Flujo alternativo — Nombre duplicado:**
- En el paso 3, el sistema muestra: "Ya existe un rubro con ese nombre."

**Flujo principal — Editar rubro:**
1. El usuario selecciona "Editar" en un rubro (ruta `/rubros/editar/{Id}`).
2. Modifica Nombre o Descripcion.
3. El sistema valida nombre duplicado excluyendo el rubro actual.
4. El sistema guarda los cambios y redirige al listado.

**Flujo principal — Activar / Desactivar rubro:**
1. El usuario selecciona "Desactivar" en un rubro activo (o "Activar" en uno inactivo).
2. El sistema cambia el estado `Activo` (baja logica).
3. El sistema muestra mensaje de confirmacion.

---

## CU-14 — Asignacion de Conceptos a un Rubro

**Actor:** Usuario autenticado
**Precondicion:** El rubro existe.
**Ruta:** `/rubros/{Id}/conceptos`

**Flujo principal:**
1. El usuario selecciona "Conceptos" en un rubro del listado.
2. El sistema muestra todos los conceptos del catalogo con su estado de asignacion al rubro.
3. Para agregar un concepto, el usuario hace click en "Agregar" en la fila correspondiente.
4. Para quitar un concepto, el usuario hace click en "Quitar" en la fila correspondiente.
5. El sistema actualiza la asignacion de inmediato y muestra confirmacion.

**Restricciones:**
- Un mismo concepto puede asignarse a multiples rubros.
- No hay cantidad minima ni maxima de conceptos por rubro.

---

## CU-15 — Reporte Resumen por Rubro

**Actor:** Usuario autenticado
**Precondicion:** El usuario esta autenticado.
**Ruta:** `/reportes/resumen-rubros`

**Flujo principal:**
1. El usuario selecciona mes y anio y hace click en "Ver Resumen".
2. El sistema agrupa los conceptos del presupuesto por rubro y muestra: Ingresos Reales, Egresos Reales y Balance Real por cada rubro.
3. Los conceptos sin rubro se agrupan bajo la fila "SIN RUBRO".
4. El nombre de cada rubro es un link que navega a `/reportes/detalle-concepto?rubroId=X&mes=M&anio=A` con el rubro y periodo pre-seleccionados.

**Flujo alternativo — Sin presupuesto para el periodo:**
- El sistema muestra: "No hay presupuesto cargado para [mes] [anio]."

---

## Estado del Documento

| Version | Fecha      | Estado            |
|---------|------------|-------------------|
| 1.0     | 2025-07-14 | Borrador inicial   |
| 1.1     | 2025-07-14 | Actualizado segun codigo implementado |
| 1.2     | 2026-06-04 | CU-13, CU-14, CU-15 incorporados; CU-10 actualizado con filtro por rubro |
