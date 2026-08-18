# CASOS DE USO — SAGF (Sistema de Administración de Gastos Familiares)

**Versión:** 1.0  
**Fecha:** 2026-06-09  
**Stack:** Blazor Server (.NET 9) + SQLite + ASP.NET Identity + Google OAuth  
**Fuente:** Generado a partir del análisis del código fuente existente.

---

## Índice de Casos de Uso

| ID | Nombre | Módulo |
|---|---|---|
| CU-01 | Registro de cuenta local | Autenticación |
| CU-02 | Inicio de sesión con email y contraseña | Autenticación |
| CU-03 | Inicio de sesión con Google OAuth | Autenticación |
| CU-04 | Cierre de sesión | Autenticación |
| CU-05 | Crear o editar un Rubro | Rubros |
| CU-06 | Asignar / desasignar Conceptos a un Rubro | Rubros |
| CU-07 | Crear o editar un Concepto | Conceptos |
| CU-08 | Crear Presupuesto Mensual | Presupuestos |
| CU-09 | Editar Presupuesto Mensual | Presupuestos |
| CU-10 | Registrar un movimiento (gasto o ingreso) | Movimientos |
| CU-11 | Editar un movimiento existente | Movimientos |
| CU-12 | Listar y filtrar movimientos | Movimientos |
| CU-13 | Eliminar un movimiento | Movimientos |
| CU-14 | Ver Resumen Mensual | Reportes |
| CU-15 | Ver Comparativo Anual | Reportes |
| CU-16 | Ver Aporte por Usuario | Reportes |
| CU-17 | Ver Resumen por Rubro | Reportes |
| CU-18 | Ver Detalle por Concepto | Reportes |
| CU-19 | Gestionar estado de usuarios (activar / desactivar) | Administración |
| CU-20 | Crear Presupuesto Personal | Presupuesto Personal |
| CU-21 | Editar Presupuesto Personal | Presupuesto Personal |
| CU-22 | Eliminar Presupuesto Personal | Presupuesto Personal |
| CU-23 | Registrar avance en Presupuesto Personal | Presupuesto Personal |
| CU-24 | Copiar presupuestos del mes anterior | Presupuesto Personal |
| CU-25 | Ver Seguimiento de Gastos | Seguimiento de Gastos |

---

## Módulo: Autenticación

---

### CU-01: Registro de cuenta local

- **Descripción:** Un usuario nuevo crea una cuenta en la aplicación mediante email y contraseña desde la pantalla `/registro`.
- **Actores:** Usuario Anónimo
- **Precondiciones:**
  - El usuario no tiene una cuenta activa en la aplicación.
  - El email del usuario debe estar incluido en la lista `EmailsAutorizados` definida en `appsettings.json` (si la lista está vacía, cualquier email es válido).
- **Flujo Principal:**
  1. El usuario navega a `/registro`.
  2. El usuario ingresa Nombre Completo, Email, Contraseña y Confirmación de Contraseña.
  3. El usuario hace click en "Crear cuenta".
  4. El sistema valida que todos los campos sean no vacíos.
  5. El sistema valida que la contraseña y la confirmación coincidan.
  6. El sistema valida que el email esté en la lista de autorizados.
  7. El sistema invoca `UserManager.CreateAsync()` con las reglas de contraseña de ASP.NET Identity.
  8. Si la creación es exitosa, el sistema redirige a `/auth/login-directo` para autenticar automáticamente al usuario.
  9. El sistema redirige al inicio (`/`).
- **Flujos Alternativos / Excepciones:**
  - *A1 (Campo vacío):* Si Nombre, Email o Contraseña están vacíos, el sistema muestra el mensaje de error correspondiente y no llama al servidor.
  - *A2 (Contraseñas no coinciden):* Si `password != confirmPassword`, el sistema muestra "Las contraseñas no coinciden." y detiene el proceso.
  - *A3 (Email no autorizado):* Si el email no figura en `EmailsAutorizados`, el sistema muestra "Este email no está autorizado para registrarse en la aplicación." y detiene el proceso.
  - *E1 (Email duplicado):* Si `UserManager` retorna un error de email ya registrado, el sistema muestra los errores de Identity (ej. "Email ya está en uso") y no crea la cuenta.
  - *E2 (Contraseña débil):* Si la contraseña no cumple las reglas de complejidad de Identity, el sistema muestra los errores retornados y no crea la cuenta.
- **Postcondiciones:** El usuario queda registrado en la base de datos (tabla `AspNetUsers`) con `Activo = true` y es redirigido autenticado al inicio de la aplicación.

---

### CU-02: Inicio de sesión con email y contraseña

- **Descripción:** Un usuario registrado localmente accede a la aplicación ingresando su email y contraseña desde la pantalla `/login`.
- **Actores:** Usuario Registrado (cuenta local)
- **Precondiciones:**
  - El usuario posee una cuenta local activa.
  - El email del usuario está en la lista `EmailsAutorizados`.
- **Flujo Principal:**
  1. El usuario navega a `/login`.
  2. El usuario ingresa su email y contraseña.
  3. El usuario hace click en "Ingresar".
  4. El formulario realiza un POST a `/auth/login`.
  5. El sistema verifica que el email esté en `EmailsAutorizados`.
  6. El sistema invoca `SignInManager.PasswordSignInAsync()`.
  7. Si las credenciales son válidas, el sistema establece la cookie de sesión persistente.
  8. El sistema redirige al `returnUrl` o al inicio (`/`).
- **Flujos Alternativos / Excepciones:**
  - *A1 (Email no autorizado):* El sistema redirige a `/login?error=Email no autorizado para acceder a esta aplicación.`.
  - *A2 (Credenciales incorrectas):* Si `SignInManager` retorna `Succeeded = false`, el sistema redirige a `/login?error=Credenciales incorrectas.`.
- **Postcondiciones:** El usuario queda autenticado con cookie persistente y accede a las funcionalidades protegidas.

---

### CU-03: Inicio de sesión con Google OAuth

- **Descripción:** Un usuario accede a la aplicación utilizando su cuenta de Google. Si no tiene cuenta local, el sistema la crea automáticamente (siempre que el email esté autorizado).
- **Actores:** Usuario Anónimo / Usuario con cuenta Google
- **Precondiciones:**
  - Las credenciales de Google OAuth (`ClientId` y `ClientSecret`) están configuradas en la aplicación.
  - El email de la cuenta Google debe estar en la lista `EmailsAutorizados`.
- **Flujo Principal:**
  1. El usuario navega a `/login` y hace click en "Ingresar con Google".
  2. El sistema redirige a `/auth/google-login`, que genera las propiedades de autenticación externa y redirige a Google.
  3. Google autentica al usuario y redirige a `/auth/google-callback`.
  4. El sistema obtiene el `ExternalLoginInfo` de Google.
  5. El sistema intenta hacer login con cuenta vinculada existente (`ExternalLoginSignInAsync`).
  6. Si la cuenta ya existe y está vinculada, el sistema establece la sesión y redirige al inicio.
  7. Si no existe, el sistema extrae email y nombre del token de Google.
  8. El sistema valida que el email esté autorizado.
  9. Si el email no tiene cuenta local, el sistema crea una (`UserManager.CreateAsync`) con `EmailConfirmed = true` y `Activo = true`.
  10. El sistema vincula el login externo y establece la sesión.
  11. El sistema redirige al inicio (`/`).
- **Flujos Alternativos / Excepciones:**
  - *E1 (Error en callback de Google):* Si `GetExternalLoginInfoAsync()` retorna `null`, el sistema redirige a `/login?error=Error al autenticar con Google.`.
  - *E2 (Sin email en token):* Si Google no provee email, el sistema redirige a `/login?error=No se pudo obtener el email de Google.`.
  - *E3 (Email no autorizado):* El sistema redirige a `/login?error=Tu cuenta de Google no está autorizada para acceder a esta aplicación.`.
  - *E4 (Error al crear usuario):* Si `UserManager.CreateAsync` falla, el sistema redirige a `/login?error=Error al crear usuario.`.
- **Postcondiciones:** El usuario queda autenticado. Si era su primer ingreso, tiene una cuenta local vinculada a Google (campo `GoogleId` poblado) con badge "Google" visible en la gestión de usuarios.

---

### CU-04: Cierre de sesión

- **Descripción:** El usuario autenticado finaliza su sesión activa en la aplicación.
- **Actores:** Usuario Autenticado
- **Precondiciones:** El usuario ha iniciado sesión.
- **Flujo Principal:**
  1. El usuario hace click en el botón de "Cerrar sesión" del layout principal.
  2. El sistema realiza un POST a `/auth/logout` con el token anti-falsificación (antiforgery).
  3. El sistema invoca `SignInManager.SignOutAsync()`, eliminando la cookie de sesión.
  4. El sistema redirige a `/login`.
- **Flujos Alternativos / Excepciones:**
  - *E1 (Token antiforgery inválido):* La petición es rechazada por el middleware con un error 400.
- **Postcondiciones:** La cookie de autenticación queda invalidada. El usuario es redirigido a la pantalla de login y no puede acceder a rutas protegidas.

---

## Módulo: Rubros

---

### CU-05: Crear o editar un Rubro

- **Descripción:** El usuario crea un nuevo Rubro o modifica el nombre/descripción de uno existente. Los Rubros son categorías agrupadores de Conceptos.
- **Actores:** Usuario Autenticado
- **Precondiciones:** El usuario ha iniciado sesión.
- **Flujo Principal:**
  1. El usuario navega a `/rubros` y hace click en "Nuevo Rubro", o hace click en "Editar" sobre un rubro existente.
  2. La pantalla `/rubros/nuevo` o `/rubros/editar/{Id}` se carga.
  3. En edición, el sistema precarga los datos del rubro existente.
  4. El usuario ingresa o modifica el Nombre (obligatorio) y la Descripción (opcional).
  5. El usuario hace click en "Guardar".
  6. El sistema verifica mediante `RubroService.ExisteNombreAsync()` que no exista otro rubro con ese nombre (excluyendo el propio ID en edición).
  7. Si no hay duplicado, el sistema guarda el rubro y redirige a `/rubros`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Nombre vacío):* La validación de `DataAnnotations` impide el submit y muestra el error de campo requerido.
  - *A2 (Nombre duplicado):* Si ya existe un rubro con el mismo nombre, el sistema muestra "Ya existe un rubro con ese nombre." y no guarda.
  - *A3 (Rubro no encontrado en edición):* Si el ID del parámetro no existe, el sistema no carga datos y el formulario queda vacío.
- **Postcondiciones:** El rubro es persistido en la base de datos (tabla `Rubros`). El usuario es redirigido al listado de rubros.

---

### CU-06: Asignar / desasignar Conceptos a un Rubro

- **Descripción:** El usuario administra qué Conceptos pertenecen a un Rubro determinado, activando o desactivando la asociación de forma individual.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - Existen Conceptos y el Rubro objetivo ya está creado.
- **Flujo Principal:**
  1. El usuario navega a `/rubros` y hace click en "Asignar Conceptos" de un rubro.
  2. El sistema carga la pantalla `/rubros/{RubroId}/conceptos`.
  3. El sistema muestra la lista completa de conceptos con su estado de asignación al rubro (Asignado / No asignado).
  4. El usuario hace click en "Agregar" sobre un concepto no asignado.
  5. El sistema llama a `RubroService.ToggleConceptoAsync()`, crea el registro en la tabla `ConceptoRubros` y muestra mensaje de confirmación.
  6. El usuario hace click en "Quitar" sobre un concepto asignado.
  7. El sistema elimina el registro de `ConceptoRubros` y muestra mensaje de confirmación.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Rubro no encontrado):* Si el `RubroId` de la URL no existe, la pantalla muestra "Cargando..." indefinidamente ya que `rubro` queda en `null`.
  - *E1 (Sin conceptos disponibles):* Si no existen conceptos en el sistema, la tabla se muestra vacía y no hay acciones posibles.
- **Postcondiciones:** La relación entre el Concepto y el Rubro queda actualizada en la tabla `ConceptoRubros`. El mensaje de confirmación desaparece automáticamente después de 2,5 segundos.

---

## Módulo: Conceptos

---

### CU-07: Crear o editar un Concepto

- **Descripción:** El usuario crea un Concepto nuevo (categoría de gasto o ingreso) o modifica uno existente, pudiendo también asignarle Rubros.
- **Actores:** Usuario Autenticado
- **Precondiciones:** El usuario ha iniciado sesión.
- **Flujo Principal:**
  1. El usuario navega a `/conceptos` y hace click en "Nuevo Concepto", o hace click en "Editar" sobre uno existente.
  2. La pantalla `/conceptos/nuevo` o `/conceptos/editar/{Id}` se carga.
  3. En edición, el sistema precarga nombre, tipo, descripción y los rubros asignados actualmente.
  4. El usuario ingresa o modifica el Nombre (obligatorio) y selecciona el Tipo (Egreso / Ingreso).
  5. El usuario puede ingresar una Descripción (opcional).
  6. Si está en modo edición, el sistema muestra los rubros activos disponibles con checkboxes para asignarlos.
  7. El usuario hace click en "Guardar".
  8. El sistema valida los campos mediante `DataAnnotationsValidator`.
  9. El sistema guarda el concepto. Si es edición, actualiza también las asignaciones de rubros.
  10. El sistema redirige a `/conceptos`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Nombre vacío):* La validación impide el submit y muestra error de campo requerido.
  - *A2 (Modo creación sin rubros):* El selector de rubros no se muestra en `/conceptos/nuevo`; la asignación de rubros solo está disponible en edición.
  - *A3 (Concepto no encontrado en edición):* Si el ID no existe, el formulario queda vacío con valores por defecto.
- **Postcondiciones:** El concepto es persistido en la tabla `Conceptos`. Las asignaciones de rubros quedan actualizadas en `ConceptoRubros`.

---

## Módulo: Presupuestos

---

### CU-08: Crear Presupuesto Mensual

- **Descripción:** El usuario define el plan financiero para un mes/año específico, especificando el importe presupuestado por cada Concepto.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - Existen Conceptos activos en el sistema.
  - No existe ya un presupuesto para el mismo mes/año.
- **Flujo Principal:**
  1. El usuario navega a `/presupuestos` y hace click en "Nuevo Presupuesto".
  2. El sistema muestra la pantalla `/presupuestos/nuevo` con el mes/año actual preseleccionados.
  3. El usuario selecciona el mes y año deseados.
  4. El sistema verifica si ya existe un presupuesto para ese período (`VerificarDuplicado`). Si existe, muestra advertencia y bloquea el guardado.
  5. El usuario puede hacer click en "Arrastrar del mes anterior" para copiar los conceptos e importes del presupuesto del mes inmediato anterior.
  6. El usuario agrega conceptos a la grilla de detalles y define el importe presupuestado para cada uno.
  7. El usuario puede ingresar una Observación (opcional).
  8. El usuario hace click en "Guardar".
  9. El sistema persiste el `PresupuestoMensual` con sus `PresupuestoMensualDetalle`.
  10. El sistema redirige a `/presupuestos`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Período ya existe):* Si al cambiar mes/año se detecta un presupuesto existente, se muestra la advertencia "Ya existe un presupuesto para [Mes] [Año]. Para modificarlo usá la opción Editar desde el listado." y el botón Guardar queda bloqueado.
  - *A2 (Sin mes anterior):* Si no existe presupuesto en el mes anterior al arrastrar, el sistema no carga ningún detalle (comportamiento silencioso).
  - *A3 (Sin conceptos agregados):* El sistema puede guardar un presupuesto sin detalles; no hay validación mínima de ítems.
- **Postcondiciones:** El presupuesto mensual es creado en la tabla `PresupuestosMensuales` con sus detalles en `PresupuestoMensualesDetalles`.

---

### CU-09: Editar Presupuesto Mensual

- **Descripción:** El usuario modifica los importes presupuestados o agrega/quita conceptos de un presupuesto mensual ya existente.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - El presupuesto a editar existe.
- **Flujo Principal:**
  1. El usuario navega a `/presupuestos`, localiza el presupuesto y hace click en "Editar".
  2. El sistema carga la pantalla `/presupuestos/editar/{Id}` con los datos del presupuesto.
  3. El selector de mes/año no se muestra (el período es inmutable en edición).
  4. El usuario modifica importes en los conceptos existentes.
  5. El usuario puede agregar nuevos conceptos a la grilla o quitar conceptos que no tengan gastos registrados.
  6. El usuario hace click en "Guardar".
  7. El sistema persiste los cambios.
  8. El sistema redirige a `/presupuestos`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Concepto con gastos):* El botón "Quitar" del concepto aparece deshabilitado (`disabled="@detalle.TieneGastos"`) si ese concepto ya tiene movimientos registrados en ese presupuesto, evitando inconsistencias.
- **Postcondiciones:** Los detalles del presupuesto quedan actualizados en la base de datos.

---

## Módulo: Movimientos (Gastos e Ingresos)

---

### CU-10: Registrar un movimiento (gasto o ingreso)

- **Descripción:** El usuario registra un movimiento financiero real (egreso o ingreso) asociado a un Concepto y a un período presupuestado.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - Existen Conceptos activos.
  - Existe un Presupuesto Mensual para el período de la fecha seleccionada.
- **Flujo Principal:**
  1. El usuario navega a `/gastos` y hace click en "+ Cargar Gasto".
  2. El sistema carga la pantalla `/gastos/nuevo` con la fecha actual y los conceptos activos.
  3. El usuario selecciona un Concepto del desplegable.
  4. El sistema muestra el indicador de presupuesto: importe presupuestado, gastado hasta el momento y saldo disponible para ese concepto en el período actual.
  5. Si el concepto supera el presupuesto, se muestra el badge "Supera el presupuesto" en rojo (advertencia no bloqueante).
  6. El usuario selecciona una Fecha (no puede ser futura; `max="hoy"`).
  7. El usuario ingresa el Importe.
  8. El usuario puede ingresar una Descripción (opcional, máx. 500 caracteres).
  9. El usuario hace click en "Guardar".
  10. El sistema valida que se haya seleccionado un concepto, que el importe sea mayor a cero y que exista un presupuesto para el período de la fecha.
  11. El sistema registra el movimiento vinculado al presupuesto mensual correspondiente.
  12. El sistema redirige a `/gastos`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin concepto seleccionado):* El sistema muestra "Debe seleccionar un concepto." y no guarda.
  - *A2 (Importe <= 0):* El sistema muestra "El importe debe ser mayor a cero." y no guarda.
  - *A3 (Sin presupuesto para el período):* Al cambiar la fecha, si no existe presupuesto para ese mes/año, el sistema muestra advertencia: "No existe presupuesto para [Mes Año]. Podra guardar el gasto pero no tendra presupuesto asociado." Al intentar guardar, bloquea con error: "No existe presupuesto para [Mes Año]. Cree el presupuesto primero."
  - *A4 (Concepto sin importe presupuestado):* El sistema muestra "Este concepto no tiene importe presupuestado para el periodo seleccionado." (advertencia no bloqueante; permite guardar).
  - *E1 (Usuario no identificado):* Si no se puede obtener el ID del usuario de la sesión, el sistema muestra "No se pudo identificar el usuario. Debe iniciar sesion." y no guarda.
- **Postcondiciones:** El movimiento queda registrado en la tabla `Gastos` vinculado al `PresupuestoMensualId` correspondiente y al `UsuarioId` del usuario autenticado.

---

### CU-11: Editar un movimiento existente

- **Descripción:** El usuario modifica los datos de un movimiento ya registrado (concepto, fecha, importe o descripción).
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - El movimiento a editar existe en el sistema.
- **Flujo Principal:**
  1. El usuario navega a `/gastos`, localiza el movimiento y hace click en "Editar".
  2. El sistema carga la pantalla `/gastos/editar/{Id}` con los datos actuales del movimiento.
  3. El sistema muestra el indicador de presupuesto excluyendo el importe del movimiento actual (para no duplicar en el cálculo de gastado).
  4. El usuario modifica los datos que desee.
  5. El usuario hace click en "Guardar".
  6. El sistema aplica las mismas validaciones que en CU-10.
  7. El sistema actualiza el movimiento en la base de datos.
  8. El sistema redirige a `/gastos`.
- **Flujos Alternativos / Excepciones:**
  - Los mismos que CU-10 (A1 a A3, E1).
  - *A5 (Movimiento no encontrado):* Si el ID no existe, el formulario queda con valores vacíos/por defecto.
- **Postcondiciones:** El movimiento queda actualizado en la tabla `Gastos` con los nuevos valores.

---

### CU-12: Listar y filtrar movimientos

- **Descripción:** El usuario visualiza la lista de movimientos registrados, pudiendo filtrar por mes, año y usuario.
- **Actores:** Usuario Autenticado
- **Precondiciones:** El usuario ha iniciado sesión.
- **Flujo Principal:**
  1. El usuario navega a `/gastos`.
  2. El sistema carga por defecto los movimientos del mes y año actual, mostrando todos los usuarios.
  3. El usuario selecciona un Mes, Año y/o Usuario del filtro.
  4. El usuario hace click en "Filtrar".
  5. El sistema recarga la lista aplicando los filtros seleccionados.
  6. La tabla muestra: Fecha, Concepto, Tipo (Ingreso/Egreso con badge de color), Importe, Usuario y Descripción.
  7. El pie de tabla muestra el total de Ingresos y el total de Egresos del período filtrado.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin movimientos en el período):* El sistema muestra "No hay gastos registrados para el periodo seleccionado." en lugar de la tabla.
- **Postcondiciones:** La lista refleja los movimientos que coinciden con los filtros aplicados.

---

### CU-13: Eliminar un movimiento

- **Descripción:** El usuario elimina permanentemente un movimiento registrado, previa confirmación mediante un modal.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - El movimiento a eliminar existe.
- **Flujo Principal:**
  1. El usuario hace click en "Eliminar" sobre un movimiento en `/gastos`.
  2. El sistema muestra un modal de confirmación con los datos del movimiento (concepto, fecha, importe).
  3. El usuario hace click en "Sí, eliminar".
  4. El sistema elimina el movimiento de la base de datos.
  5. El sistema actualiza la lista y muestra mensaje de confirmación.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Cancelar):* El usuario hace click en "Cancelar" o cierra el modal; el movimiento no se elimina.
- **Postcondiciones:** El movimiento es eliminado de la tabla `Gastos`. La lista se actualiza reflejando el estado actual.

---

## Módulo: Reportes

---

### CU-14: Ver Resumen Mensual

- **Descripción:** El usuario consulta el resumen de ejecución presupuestaria de un mes/año específico, comparando importes presupuestados contra importes reales (gastados), con vista por Concepto o por Rubro.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - Existe al menos un Presupuesto Mensual para el período consultado.
- **Flujo Principal:**
  1. El usuario navega a `/reportes/resumen-mensual`.
  2. El usuario selecciona el Mes y Año.
  3. El usuario hace click en "Ver Resumen".
  4. El sistema consulta `PresupuestoService` para obtener los datos del período.
  5. El sistema muestra tablas separadas para Ingresos y Egresos con columnas: Concepto, Presupuestado, Real, Diferencia y barra de progreso de ejecución porcentual.
  6. El usuario puede alternar la vista entre "Por Concepto" y "Por Rubro" mediante los botones de toggle.
  7. Las filas muestran colores semánticos: diferencia positiva en verde, negativa en rojo.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin datos antes de consultar):* El sistema muestra "Seleccioná un período y hacé click en 'Ver Resumen'." hasta que el usuario haga click.
  - *A2 (Sin presupuesto para el período):* El sistema muestra "No hay presupuesto cargado para [Mes] [Año]."
- **Postcondiciones:** El usuario visualiza el estado de ejecución del presupuesto del período seleccionado.

---

### CU-15: Ver Comparativo Anual

- **Descripción:** El usuario consulta una tabla comparativa con todos los meses de un año, mostrando ingresos presupuestados/reales, egresos presupuestados/reales, balance presupuestado/real y desvío por mes.
- **Actores:** Usuario Autenticado
- **Precondiciones:** El usuario ha iniciado sesión.
- **Flujo Principal:**
  1. El usuario navega a `/reportes/comparativo-anual`.
  2. El usuario selecciona el Año (rango: año actual - 2 hasta año actual + 1).
  3. El usuario hace click en "Ver Comparativo".
  4. El sistema consulta los 12 meses del año seleccionado.
  5. El sistema muestra una fila por mes. Los meses sin presupuesto muestran "Sin presupuesto" en gris.
  6. Los valores numéricos se colorean: verde para positivos/favorable, rojo/naranja para negativo/desfavorable.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin datos antes de consultar):* El sistema muestra "Seleccioná un año y hacé click en 'Ver Comparativo'." hasta que el usuario actúe.
  - *A2 (Año sin presupuestos):* El sistema muestra "No hay presupuestos cargados para el año [Año]."
- **Postcondiciones:** El usuario visualiza el comparativo anual completo con todos los períodos disponibles.

---

### CU-16: Ver Aporte por Usuario

- **Descripción:** El usuario consulta cuánto ha aportado (en ingresos y egresos) cada usuario del sistema en un período dado, visualizando también un gráfico de barras comparativo.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - Existen movimientos registrados por al menos un usuario en el período.
- **Flujo Principal:**
  1. El usuario navega a `/reportes/aporte-usuario`.
  2. El usuario selecciona el Mes y Año.
  3. El usuario hace click en "Ver Aportes".
  4. El sistema obtiene los movimientos del período agrupados por usuario y tipo (Ingreso/Egreso).
  5. El sistema renderiza un gráfico de barras (Chart.js) con Ingresos vs. Egresos por usuario.
  6. El sistema muestra tarjetas individuales por usuario con: Ingresos registrados, Egresos registrados, Balance neto y cantidad de movimientos.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin datos antes de consultar):* El sistema muestra "Seleccioná un período y hacé click en 'Ver Aportes'." hasta que el usuario actúe.
  - *A2 (Sin movimientos en el período):* El sistema muestra "No hay movimientos registrados en [Mes] [Año]."
- **Postcondiciones:** El usuario visualiza la distribución de aportes por usuario en el período seleccionado.

---

### CU-17: Ver Resumen por Rubro

- **Descripción:** El usuario consulta el resumen financiero real del período agrupado por Rubro, mostrando Ingresos Reales, Egresos Reales y Balance Real por cada rubro.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - Existen Rubros con Conceptos asignados y movimientos registrados.
- **Flujo Principal:**
  1. El usuario navega a `/reportes/resumen-rubros`.
  2. El usuario selecciona el Mes y Año.
  3. El usuario hace click en "Ver Resumen".
  4. El sistema obtiene los datos agrupados por rubro.
  5. La tabla muestra: Rubro (como link hacia CU-18), Ingresos Reales, Egresos Reales y Balance Real.
  6. El usuario puede hacer click en el nombre del Rubro para navegar al detalle por concepto de ese rubro.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin datos antes de consultar):* El sistema muestra "Selecciona un periodo y presiona Ver Resumen." hasta que el usuario actúe.
  - *A2 (Sin presupuesto para el período):* El sistema muestra "No hay presupuesto cargado para [Mes] [Año]."
- **Postcondiciones:** El usuario visualiza el balance por rubro del período. Puede navegar al detalle de un rubro específico.

---

### CU-18: Ver Detalle por Concepto

- **Descripción:** El usuario consulta el desglose de movimientos reales de un Concepto específico en un período, con capacidad de filtrar por Rubro primero y luego por Concepto. Incluye una vista gráfica que muestra la distribución del gasto por usuario mediante un gráfico de torta (donut).
- **Actores:** Usuario Autenticado
- **Precondiciones:** El usuario ha iniciado sesión.
- **Flujo Principal:**
  1. El usuario navega a `/reportes/detalle-concepto` (directamente o desde CU-17 vía link con parámetros pre-cargados).
  2. El usuario selecciona Mes, Año, Rubro (opcional) y Concepto.
  3. Al seleccionar un Rubro, el desplegable de Conceptos se filtra mostrando solo los conceptos del rubro elegido (consulta a BD por `RubroService.GetByIdAsync`).
  4. El usuario hace click en "Ver Detalle".
  5. El sistema muestra las tarjetas de resumen: Presupuestado, Total Real y Diferencia.
  6. El sistema muestra un **gráfico de torta (donut)** con la distribución del importe total por usuario, calculado a partir de los movimientos del período.
  7. El sistema muestra la tabla de movimientos individuales del concepto en el período: Fecha, Usuario, Importe, Descripción.
  8. El usuario puede alternar entre la **vista de tabla** y la **vista gráfica** mediante botones de toggle (Por Tabla / Por Usuario).
- **Flujos Alternativos / Excepciones:**
  - *A1 (Rubro sin conceptos asignados):* El sistema muestra "El rubro seleccionado no tiene conceptos asignados." debajo del selector de conceptos.
  - *A2 (Sin movimientos para el concepto/período):* El sistema muestra "No hay gastos para el concepto seleccionado en [Mes] [Año]." y no renderiza ni tabla ni gráfico.
  - *A3 (Un solo usuario con movimientos):* El gráfico de torta muestra un único segmento al 100% para ese usuario; es un comportamiento válido y esperado.
  - *A4 (Sin concepto seleccionado al hacer click en "Ver Detalle"):* El sistema muestra el mensaje de error "Debe seleccionar un concepto para ver el detalle." y no realiza la consulta.
- **Postcondiciones:** El usuario visualiza el detalle de movimientos del concepto en el período seleccionado, con la opción de ver la distribución gráfica por usuario.

---

## Módulo: Presupuesto Personal

---

### CU-20: Crear Presupuesto Personal

- **Descripción:** El usuario crea un presupuesto personal independiente del presupuesto familiar mensual. Cada presupuesto personal representa una meta financiera individual (ej. "Ahorro para viaje", "Límite de gastos personales del mes", "Fondo para regalos") asociada a un mes y año específico. No afecta los cálculos del presupuesto mensual del hogar ni los reportes generales.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - No existe otro presupuesto personal con el mismo nombre, mes y año para el mismo usuario.
- **Flujo Principal:**
  1. El usuario navega a `/presupuesto-personal`.
  2. El sistema carga la lista filtrada por el mes y año actual, mostrando los filtros de mes/año en la parte superior (el mes actual preseleccionado).
  3. El usuario puede cambiar el filtro de mes a "Todos los meses" para ver todos los presupuestos del año, o seleccionar otro mes.
  4. El usuario hace click en "+ Nuevo Presupuesto Personal".
  5. El sistema carga el formulario `/presupuesto-personal/nuevo` con el mes y año actual preseleccionados.
  6. El usuario selecciona el **Mes** y **Año** al que pertenece el presupuesto.
  7. Al cambiar mes/año, el sistema verifica si ya existe un presupuesto con ese nombre para el período (`VerificarDuplicado`). Si existe, muestra advertencia y bloquea el guardado.
  8. El usuario ingresa:
     - **Nombre** del presupuesto (obligatorio, ej. "Viaje a la costa").
     - **Descripción** (opcional).
     - **Monto Objetivo** (obligatorio, > 0).
     - **Monto Actual** (opcional, por defecto 0).
  9. El usuario hace click en "Guardar".
  10. El sistema valida que el nombre no esté vacío y el monto objetivo > 0.
  11. El sistema verifica que no exista un presupuesto con el mismo nombre, mes y año (incluyendo el ID actual en edición).
  12. El sistema persiste el presupuesto personal en la tabla `PresupuestosPersonales` asociado al `UsuarioId` del usuario autenticado.
  13. El sistema redirige a `/presupuesto-personal`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Monto objetivo inválido):* Si el monto objetivo es 0 o negativo, el sistema muestra "El monto objetivo debe ser mayor a cero." y no guarda.
  - *A2 (Nombre duplicado en el período):* Si ya existe un presupuesto personal con el mismo nombre para el mes/año seleccionado, el sistema muestra "Ya existe un presupuesto personal con ese nombre para este período." y no guarda.
  - *A3 (Nombre vacío):* Si no se ingresa nombre, el sistema muestra "El nombre es obligatorio." y no guarda.
  - *E1 (Error al guardar):* Si ocurre un error de base de datos, el sistema muestra un mensaje genérico de error.
- **Postcondiciones:** El presupuesto personal queda registrado en la base de datos con estado `Activo`, asociado al mes y año seleccionados, visible solo para el usuario que lo creó. No afecta ningún otro módulo del sistema.

---

### CU-21: Editar Presupuesto Personal

- **Descripción:** El usuario modifica los datos de uno de sus presupuestos personales (nombre, montos, mes/año, estado).
- **Actores:** Usuario Autenticado (propietario del presupuesto)
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - El presupuesto personal a editar existe y pertenece al usuario autenticado.
- **Flujo Principal:**
  1. El usuario navega a `/presupuesto-personal`.
  2. El sistema muestra la lista de sus presupuestos personales.
  3. El usuario hace click en "Editar" sobre un presupuesto existente.
  4. El sistema carga `/presupuesto-personal/editar/{Id}` con los datos actuales.
  5. El usuario modifica los campos que desee (nombre, descripción, montos, mes/año, estado).
  6. El usuario puede cambiar el **Estado** entre: Activo, Completado, Cancelado.
  7. El usuario hace click en "Guardar".
  8. El sistema valida que el presupuesto pertenezca al usuario actual (seguridad).
  9. El sistema persiste los cambios.
  10. El sistema redirige a `/presupuesto-personal`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Presupuesto no encontrado):* Si el ID no existe o no pertenece al usuario, el sistema redirige a `/presupuesto-personal` con un mensaje de error.
  - *A2 (Monto objetivo inválido):* Misma validación que CU-20.
- **Postcondiciones:** El presupuesto personal queda actualizado en la base de datos. No afecta ningún otro módulo.

---

### CU-22: Eliminar Presupuesto Personal

- **Descripción:** El usuario elimina permanentemente uno de sus presupuestos personales, previa confirmación.
- **Actores:** Usuario Autenticado (propietario)
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - El presupuesto personal a eliminar existe y pertenece al usuario.
- **Flujo Principal:**
  1. El usuario navega a `/presupuesto-personal`.
  2. El usuario hace click en "Eliminar" sobre un presupuesto personal.
  3. El sistema muestra un modal de confirmación con el nombre del presupuesto.
  4. El usuario confirma la eliminación.
  5. El sistema verifica que el presupuesto pertenezca al usuario.
  6. El sistema elimina el registro de la base de datos.
  7. El sistema actualiza la lista y muestra mensaje de confirmación.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Cancelar):* El usuario cierra el modal o hace click en "Cancelar"; no se elimina nada.
  - *E1 (Error de integridad):* Si hay registros dependientes (avances), el sistema elimina en cascada o muestra un mensaje de error.
- **Postcondiciones:** El presupuesto personal es eliminado de la base de datos. No afecta ningún otro módulo.

---

### CU-23: Registrar avance en Presupuesto Personal

- **Descripción:** El usuario actualiza manualmente el monto actual de un presupuesto personal para reflejar el progreso hacia su meta (ej. "ahorré $50", "gasté $30 del presupuesto personal").
- **Actores:** Usuario Autenticado (propietario)
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - El presupuesto personal existe, pertenece al usuario y está en estado `Activo`.
- **Flujo Principal:**
  1. El usuario navega a `/presupuesto-personal`.
  2. El usuario localiza un presupuesto personal y hace click en "Registrar Avance".
  3. El sistema muestra un diálogo/modal simple con un campo para el nuevo **Monto Actual**.
  4. El usuario ingresa el nuevo monto acumulado (no un incremento, sino el total actual).
  5. El usuario hace click en "Guardar".
  6. El sistema actualiza el `MontoActual` del presupuesto.
  7. Si `MontoActual >= MontoObjetivo`, el sistema sugiere (no obliga) cambiar el estado a `Completado`.
  8. El sistema cierra el diálogo y actualiza la lista mostrando el progreso (barra de avance).
- **Flujos Alternativos / Excepciones:**
  - *A1 (Monto negativo):* Si el monto actual ingresado es menor a 0, el sistema muestra "El monto actual no puede ser negativo." y no guarda.
  - *A2 (Presupuesto completado):* Si el presupuesto ya está en estado `Completado`, el sistema puede mostrar un mensaje y no permitir más avances (o permitir sobrepaso de meta según regla de negocio).
- **Postcondiciones:** El `MontoActual` del presupuesto personal queda actualizado. La barra de progreso visual refleja el nuevo avance. El estado puede cambiarse a `Completado` manual o sugerido.

---

### CU-24: Copiar presupuestos del mes anterior

- **Descripción:** El usuario copia todos sus presupuestos personales del mes inmediato anterior al mes actual o al mes seleccionado en el filtro, evitando duplicados por nombre. El monto actual de cada presupuesto copiado se reinicia a 0.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - Existe al menos un presupuesto personal en el mes anterior registrado por el usuario.
  - No existe ya un presupuesto con el mismo nombre en el mes destino (los duplicados se omiten automáticamente).
- **Flujo Principal:**
  1. El usuario navega a `/presupuesto-personal`.
  2. El sistema carga la lista filtrada por el mes y año actual (mes actual preseleccionado).
  3. El usuario puede cambiar el filtro al mes/año destino deseado.
  4. El usuario hace click en "Copiar del mes anterior".
  5. El sistema calcula el mes anterior (con manejo de cambio de año: enero → diciembre del año anterior).
  6. El sistema obtiene todos los presupuestos personales del usuario en el mes anterior.
  7. Para cada presupuesto del mes anterior, si no existe ya uno con el mismo nombre en el mes destino, lo crea con los mismos datos (nombre, descripción, monto objetivo), pero con `MontoActual = 0` y estado `Activo`.
  8. El sistema muestra un mensaje de éxito indicando cuántos presupuestos se copiaron.
  9. La lista se actualiza mostrando los nuevos presupuestos.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin mes anterior):* Si no existen presupuestos personales en el mes anterior, el sistema muestra un mensaje informativo: "No hay presupuestos del mes anterior para copiar, o ya existen todos en el mes actual."
  - *A2 (Todos duplicados):* Si todos los presupuestos del mes anterior ya existen en el mes destino, el sistema muestra el mismo mensaje de A1, ya que no se copió ninguno.
- **Postcondiciones:** Los presupuestos del mes anterior quedan copiados en el mes destino con `MontoActual = 0`. Los presupuestos existentes en el mes destino no se modifican ni duplican.

---

## Módulo: Seguimiento de Gastos

---

### CU-25: Ver Seguimiento de Gastos

- **Descripción:** El usuario arma un seguimiento personalizado tildando un conjunto de conceptos (ingresos y/o egresos activos) y visualiza un gráfico de líneas que compara, mes a mes, el importe **presupuestado** contra el importe **cargado como gasto** (de todo el grupo familiar) para ese conjunto, a lo largo de los últimos 3, 6 o 12 meses. La última selección marcada queda guardada por usuario y se propone automáticamente (pre-tildeada) en las próximas visitas a la sección.
- **Actores:** Usuario Autenticado
- **Precondiciones:**
  - El usuario ha iniciado sesión.
  - Existen Conceptos activos en el sistema.
  - Existen Presupuestos Mensuales en al menos algunos de los meses del período consultado (los meses sin presupuesto se muestran con valor 0).
- **Flujo Principal:**
  1. El usuario ingresa a la sección desde el menú ("Seguimiento de Gastos") o desde la pantalla principal (tarjeta de acceso rápido).
  2. El sistema carga la lista de todos los conceptos activos (Ingresos y Egresos) agrupados por tipo.
  3. Si el usuario ya guardó una selección anteriormente, el sistema la precarga: la cantidad de meses guardada y los conceptos previamente tildados quedan preseleccionados, y se genera el gráfico automáticamente.
  4. El usuario selecciona la **Cantidad de meses** (3, 6 o 12).
  5. El usuario tilda los conceptos que desea seguir.
  6. El usuario hace click en "Ver Seguimiento".
  7. El sistema guarda automáticamente la selección actual (conceptos + cantidad de meses) como la preferencia del usuario en la tabla `SeguimientosGastos`.
  8. El sistema calcula, para cada mes del período, la suma de `ImportePresupuestado` de los conceptos seleccionados en el `PresupuestoMensual` de ese mes y la suma de `Importe` de los `Gastos` (de todos los usuarios) asociados a ese presupuesto con los conceptos seleccionados.
  9. El sistema renderiza un **gráfico de líneas curvas** (Chart.js) con dos series: **Presupuestado** en verde y **Gastado** en azul, con la leyenda de los conceptos seguidos.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin conceptos seleccionados):* Si el usuario hace click en "Ver Seguimiento" sin tildar ningún concepto, el sistema no genera gráfico y destruye el existente.
  - *A2 (Sin conceptos activos):* El sistema muestra "No hay conceptos activos. Creá conceptos primero." y no presenta la lista para tildar.
  - *A3 (Mes sin presupuesto):* Los meses del período sin `PresupuestoMensual` cargado se muestran con valores 0 en ambas series (línea plana en 0).
  - *E1 (Usuario no identificado):* Si no se puede obtener el ID del usuario de la sesión, el sistema muestra un mensaje de error y no guarda la preferencia.
- **Postcondiciones:** El gráfico muestra la evolución comparada presupuestado vs. gastado del conjunto de conceptos seleccionado. La selección queda persistida en la tabla `SeguimientosGastos` asociada al `UsuarioId` del usuario autenticado, lista para proponerse en el próximo ingreso a la sección.

---

## Módulo: Administración

---

### CU-19: Gestionar estado de usuarios (activar / desactivar)

- **Descripción:** El administrador (cualquier usuario autenticado con acceso a `/usuarios`) puede activar o desactivar usuarios del sistema. Un usuario desactivado no puede ser autenticado.
- **Actores:** Usuario Autenticado
- **Precondiciones:** El usuario ha iniciado sesión y navega a `/usuarios`.
- **Flujo Principal:**
  1. El usuario navega a `/usuarios`.
  2. El sistema muestra la lista de todos los usuarios registrados con: Nombre, Email, Fecha de registro, tipo de cuenta (Google / Local) y estado (Activo / Inactivo).
  3. El usuario hace click en "Desactivar" sobre un usuario activo.
  4. El sistema llama a `UsuarioService.ToggleActivoAsync()`, cambia el campo `Activo` a `false`.
  5. El botón cambia a "Activar" y el badge de estado pasa a rojo "Inactivo".
  6. El usuario puede hacer click en "Activar" para revertir el estado.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin usuarios):* El sistema muestra "No hay usuarios registrados."
  - *A2 (Auto-desactivación):* No hay restricción técnica implementada para que un usuario se desactive a sí mismo; queda como riesgo operativo.
- **Postcondiciones:** El campo `Activo` del usuario queda actualizado en la base de datos. El cambio de estado se refleja visualmente de inmediato.

---

*Documento generado automáticamente a partir del código fuente. Mantener actualizado ante cualquier cambio funcional.*
