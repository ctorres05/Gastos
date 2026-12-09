# CASOS DE USO — SAGF (Sistema de Administración de Gastos Familiares)

**Versión:** 2.1 (deudas)  
**Fecha:** 2026-12-09  
**Stack:** Blazor Web App con interfaz WebAssembly (.NET 9) + API mínima + PostgreSQL (Neon) + ASP.NET Identity + Google OAuth  
**Fuente:** Revisión del código fuente después del rediseño "grafito" (pantallas, `AuthController`, `ApiEndpoints` y servicios).

> **Cómo leer este documento.** Cada caso de uso describe lo que la aplicación hace **hoy**. Las validaciones de cada caso están en la sección **Controles** del caso. Indican dónde se aplica cada una: **[P]** en la pantalla (navegador) y **[S]** en el servidor (API o servicio). Los defectos del código no figuran como flujos alternativos. Están en la sección final **Hallazgos**, con un ID `H-xx`.

---

## Índice de Casos de Uso

| ID | Nombre | Módulo |
|---|---|---|
| CU-01 | Registro de cuenta local | Autenticación |
| CU-02 | Inicio de sesión con email y contraseña | Autenticación |
| CU-03 | Inicio de sesión con Google | Autenticación |
| CU-04 | Cierre de sesión | Autenticación |
| CU-27 | Ver la pantalla de Inicio | Inicio |
| CU-05 | Crear o editar un Rubro | Rubros |
| CU-06 | Asignar / quitar Conceptos de un Rubro | Rubros |
| CU-28 | Activar / desactivar un Concepto o un Rubro | Conceptos y Rubros |
| CU-07 | Crear o editar un Concepto | Conceptos |
| CU-08 | Crear Presupuesto Mensual | Presupuestos |
| CU-09 | Editar Presupuesto Mensual | Presupuestos |
| CU-10 | Cargar un gasto (egreso o ingreso) | Gastos |
| CU-11 | Editar un gasto | Gastos |
| CU-12 | Listar y filtrar gastos | Gastos |
| CU-13 | Eliminar un gasto | Gastos |
| CU-14 | Ver Resumen Mensual | Reportes |
| CU-15 | Ver Comparativo Anual | Reportes |
| CU-16 | Ver Aporte por Usuario | Reportes |
| CU-17 | Ver Resumen por Rubro | Reportes |
| CU-18 | Ver Detalle por Concepto | Reportes |
| CU-26 | Ver Egresos por Rubro (gráfico de dona) | Reportes |
| CU-19 | Activar / desactivar usuarios | Administración |
| CU-20 | Crear Presupuesto Personal | Presupuesto Personal |
| CU-21 | Editar Presupuesto Personal | Presupuesto Personal |
| CU-22 | Eliminar Presupuesto Personal | Presupuesto Personal |
| CU-23 | Registrar avance en Presupuesto Personal | Presupuesto Personal |
| CU-24 | Copiar presupuestos personales del mes anterior | Presupuesto Personal |
| CU-25 | Ver Seguimiento de Gastos | Seguimiento de Gastos |
| CU-29 | Controlar las deudas del mes | Deudas |

Los números CU-01 a CU-25 se mantienen de la versión 1.0 para no romper referencias (casos de prueba, `MejorasCU.md`). Los casos nuevos son CU-26 a CU-29.

---

## Reglas generales (aplican a todos los casos)

- **Actor.** No hay roles. Todo usuario con sesión puede usar todas las pantallas, incluida la de Usuarios.
- **Datos compartidos.** Conceptos, rubros, presupuestos mensuales y gastos son de la familia: cualquier usuario los ve, los edita y los elimina, también los gastos que cargó otro usuario. Solo el **presupuesto personal** y la **configuración del seguimiento** son de cada usuario.
- **Sesión.** Las pantallas protegidas exigen sesión. Sin sesión, la API responde 401 y la pantalla lleva a `/login` **[S]**.
- **Errores del servidor.** Si un servicio rechaza una operación (`InvalidOperationException`), la API responde 400 con el mensaje. Cualquier otro error responde: "Ocurrió un error en el servidor. Probá de nuevo en unos minutos." **[S]**
- **Navegación por período.** Las pantallas que trabajan por mes usan el selector `‹ Mes Año ›` con el botón "Este mes" ("Este año" en los reportes anuales). El selector no tiene límites: se puede ir a cualquier mes o año. Al cambiar el período la pantalla se recarga sola: no hay botón "Ver" ni "Filtrar".
- **Avisos.** Los avisos de confirmación (verdes) desaparecen solos después de unos segundos.
- **Interfaz.** Tema claro u oscuro (botón sol/luna en la barra superior). En el celular hay una barra inferior con Inicio, Gastos, **Cargar**, Reportes y Más (menú completo).

---

## Módulo: Autenticación

---

### CU-01: Registro de cuenta local

- **Descripción:** Un usuario nuevo crea una cuenta con email y contraseña desde `/registro` y queda con la sesión iniciada.
- **Actores:** Usuario anónimo
- **Precondiciones:** El email está en `EmailsAutorizados` (`appsettings.json`) o esa lista está vacía.
- **Flujo Principal:**
  1. El usuario entra a `/registro` (desde "¿No tenés cuenta? Creá una" en el login).
  2. Completa Nombre completo, Email, Contraseña y "Repetí la contraseña".
  3. Hace clic en "Crear cuenta". El formulario se envía por POST a `/auth/registro`.
  4. El servidor valida los datos (ver Controles).
  5. El servidor crea el usuario con `Activo = true` (`UserManager.CreateAsync`).
  6. El servidor inicia la sesión (cookie **no** persistente) y redirige a `/`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Datos inválidos o error de Identity):* El servidor vuelve a `/registro` con todos los errores en una lista. El nombre y el email quedan cargados; las contraseñas no.
- **Controles:**
  - Campos obligatorios y formato de email: atributos `required`, `type="email"` y `maxlength="100"` (nombre) **[P]**.
  - "El nombre completo es obligatorio.", "El email es obligatorio.", "La contraseña es obligatoria." **[S]**
  - "Las contraseñas no coinciden." **[S]**
  - "Este email no está autorizado para registrarse en la aplicación." **[S]**
  - Email duplicado y complejidad de la contraseña: reglas por defecto de ASP.NET Identity, con sus mensajes **[S]**.
- **Postcondiciones:** El usuario existe en `AspNetUsers` con `Activo = true` y tiene la sesión iniciada.

---

### CU-02: Inicio de sesión con email y contraseña

- **Descripción:** Un usuario con cuenta local ingresa desde `/login`.
- **Actores:** Usuario registrado (cuenta local)
- **Precondiciones:** El usuario tiene cuenta local y su email está autorizado.
- **Flujo Principal:**
  1. El usuario entra a `/login` (o es enviado ahí con `returnUrl` al abrir una pantalla protegida).
  2. Ingresa email y contraseña y hace clic en "Ingresar". El formulario se envía por POST a `/auth/login`.
  3. El servidor verifica que el email esté autorizado.
  4. El servidor valida las credenciales (`PasswordSignInAsync`, cookie persistente).
  5. Redirige a `returnUrl` o a `/`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Email no autorizado):* Vuelve a `/login` con "Email no autorizado para acceder a esta aplicación." Se pierde el `returnUrl`.
  - *A2 (Credenciales incorrectas):* Vuelve a `/login` con "Credenciales incorrectas." y conserva el `returnUrl`.
- **Controles:**
  - Email y contraseña obligatorios (`required`) **[P]**.
  - Lista blanca `EmailsAutorizados`, sin distinguir mayúsculas **[S]**.
  - No hay bloqueo por intentos fallidos (`lockoutOnFailure: false`) **[S]**.
  - **No** se revisa `Activo`: un usuario desactivado puede ingresar (ver **H-01**).
  - El `returnUrl` no se valida como dirección local (ver **H-02**).
- **Postcondiciones:** El usuario tiene la sesión iniciada con cookie persistente.

---

### CU-03: Inicio de sesión con Google

- **Descripción:** El usuario ingresa con su cuenta de Google. Si es su primer ingreso, la app le crea la cuenta o la vincula a la cuenta local que tenga el mismo email.
- **Actores:** Usuario anónimo con cuenta de Google
- **Precondiciones:** `Authentication:Google:ClientId` y `ClientSecret` están configurados, y el email de Google está autorizado.
- **Flujo Principal:**
  1. En `/login`, el usuario hace clic en "Ingresar con Google" (`/auth/google-login`).
  2. Google autentica al usuario y vuelve a `/auth/google-callback`.
  3. Si la cuenta de Google ya está vinculada, el servidor inicia la sesión (persistente) y redirige a `/`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Primer ingreso, sin cuenta en la app):* El servidor toma el email y el nombre de Google, verifica que el email esté autorizado y crea el usuario con `GoogleId`, `EmailConfirmed = true` y `Activo = true`. Después vincula el login de Google, inicia la sesión y redirige a `/`.
  - *A2 (Primer ingreso, ya tiene cuenta local con ese email):* El servidor vincula Google a la cuenta existente e inicia la sesión. No carga `GoogleId`, así que en Usuarios sigue figurando "Email y contraseña" (ver **H-12**).
  - *E1:* Google no devuelve datos: "Error al autenticar con Google."
  - *E2:* Google no devuelve email: "No se pudo obtener el email de Google."
  - *E3:* Email no autorizado: "Tu cuenta de Google no está autorizada para acceder a esta aplicación."
  - *E4:* Falla la creación del usuario: "Error al crear usuario."
- **Controles:** Lista blanca `EmailsAutorizados` **[S]**. **No** se revisa `Activo` (ver **H-01**).
- **Postcondiciones:** El usuario tiene la sesión iniciada y su cuenta queda vinculada a Google.

---

### CU-04: Cierre de sesión

- **Descripción:** El usuario termina su sesión.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario hace clic en el ícono "Cerrar sesión" de la barra superior. Es un enlace GET a `/auth/logout`.
  2. El servidor cierra la sesión (`SignOutAsync`) y redirige a `/login`.
- **Controles:** La ruta GET no usa token antifalsificación. También existe `POST /auth/logout` con token, pero la interfaz no la usa (ver **H-10**).
- **Postcondiciones:** La cookie de sesión queda eliminada.

---

## Módulo: Inicio

---

### CU-27: Ver la pantalla de Inicio *(nuevo)*

- **Descripción:** Al entrar a `/`, el usuario ve el estado del mes en curso: cuánto entró, cuánto salió, cuánto queda, cómo vienen los rubros y los últimos movimientos.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario entra a `/` (o hace clic en "Inicio" o en el logo).
  2. El sistema muestra como título la fecha de hoy ("Miércoles 9 de diciembre") y el botón "Cargar gasto".
  3. El panel principal muestra:
     - "Disponible en {mes}" (o "Gastado de más en {mes}"): ingresos reales menos egresos reales.
     - Entró, Salió y Previsto para gastar (egresos presupuestados).
     - Una barra con el porcentaje usado de lo previsto y una marca "hoy" con el porcentaje del mes transcurrido. La barra se pone ámbar desde el 90 % y roja al pasar el 100 %.
  3b. Si el mes tiene deudas (o el anterior cerró con impagas), el panel **Deudas de {mes}** muestra:
     - Aviso en rojo si el mes anterior cerró con deudas impagas ("{Mes} cerró con N deudas impagas por $X (nombres). Queda registrada en ese mes; no se suma a {mes}.") con enlace a su resumen.
     - Cifras: Total a pagar en el mes, Pagado (% del total), Falta pagar (deudas abiertas) y Vencido sin pagar (o, si no hay nada vencido, el Próximo vencimiento).
     - Barra de avance con pagado (verde), vencido (rojo) y por pagar (gris), y la marca de hoy (porcentaje del mes transcurrido).
     - Calendario de vencimientos: línea del 1 al último día con cada deuda en su día, coloreada por estado (solo las que tienen día de vencimiento).
     - Tabla: Deuda, Vence ("Venció el 8", "Hoy", "Mañana", "12 · en 3 días"), Previsto, Pagado, Falta, Estado y botón **Pagar** (abre CU-10 con la deuda elegida), con totales. Orden: vencidas, abiertas por vencimiento y al final las pagadas. En el celular es una lista con el botón grande, sin calendario ni gráfico.
     - Cumplimiento de los últimos 6 meses: porcentaje pagado dentro de cada mes (lo pagado de más en una deuda no compensa otra). Rojo: el mes cerró con impagas; gris: mes en curso.
  4. El panel **Rubros** muestra hasta 6 rubros con egresos, primero los excedidos y después los más usados, con "Quedan $…", "Se pasó $…" o "Sin previsto". Tiene el enlace "Ver todos" al Resumen por Rubro.
  5. El panel **Últimos movimientos** muestra los 5 últimos gastos cargados del mes. Cada uno abre su edición. Tiene el enlace "Ver todos" a Gastos.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin presupuesto del mes, o error al cargar):* "Todavía no hay presupuesto para {mes}…" con el botón "Crear el presupuesto de {mes}".
  - *A2 (Sin movimientos):* "Todavía no se cargó ningún movimiento este mes."
- **Postcondiciones:** Solo consulta.

---

## Módulo: Rubros

---

### CU-05: Crear o editar un Rubro

- **Descripción:** El usuario crea un rubro (grupo de conceptos para los reportes) o cambia su nombre o su descripción.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. En `/rubros`, el usuario hace clic en "Nuevo rubro" o en "Editar" de un rubro.
  2. Se abre `/rubros/nuevo` o `/rubros/editar/{Id}`. Al editar, los datos vienen precargados.
  3. El usuario completa Nombre (obligatorio) y Descripción (opcional).
  4. Hace clic en "Crear rubro" o "Guardar cambios".
  5. El sistema guarda el rubro (nombre sin espacios al principio ni al final) y vuelve a `/rubros`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Cancelar):* Vuelve a `/rubros` sin guardar.
  - *A2 (El Id no existe):* El formulario queda vacío y al guardar no se cambia nada.
- **Controles:**
  - "El nombre es requerido." y "Maximo 150 caracteres." (descripción, máx. 500) **[P]**.
  - "Ya existe un rubro con ese nombre.": sin distinguir mayúsculas ni espacios de los extremos; al editar no se cuenta el propio rubro **[P]**. La base tiene índice único por nombre, que distingue mayúsculas **[S]**.
  - El botón se deshabilita mientras guarda ("Guardando…") **[P]**.
- **Postcondiciones:** El rubro queda guardado en `Rubros` (nuevo: `Activo = true`).

---

### CU-06: Asignar / quitar Conceptos de un Rubro

- **Descripción:** El usuario define qué conceptos forman parte de un rubro. Cada cambio se guarda al instante.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. En `/rubros`, el usuario hace clic en "Conceptos" de un rubro y se abre `/rubros/{RubroId}/conceptos`.
  2. El sistema lista **todos** los conceptos (activos e inactivos) con su tipo, su estado y un interruptor "En el rubro". Arriba muestra "X de N asignados".
  3. El usuario puede buscar por nombre y filtrar por Todos, Asignados o Sin asignar.
  4. Al mover un interruptor, el sistema agrega o quita la relación en `ConceptoRubros` y muestra "{Concepto} se agregó al rubro." o "{Concepto} se quitó del rubro." durante 3 segundos.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin coincidencias):* "Ningún concepto coincide con los filtros."
- **Controles:** Antes de crear la relación, el servidor verifica que el rubro y el concepto existan **[S]**.
- **Postcondiciones:** `ConceptoRubros` queda actualizado.
- **Defecto conocido:** Con un `RubroId` inexistente, la pantalla queda en "Cargando rubro…" sin fin (ver **H-08**).

---

### CU-28: Activar / desactivar un Concepto o un Rubro *(nuevo)*

- **Descripción:** Los conceptos y los rubros no se borran: se desactivan. Uno desactivado deja de ofrecerse donde se cargan datos nuevos, pero sus datos históricos se conservan.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. En `/conceptos` o `/rubros`, el usuario hace clic en "Desactivar" (o "Activar") de una fila.
  2. El sistema invierte `Activo`, recarga la lista y muestra "Concepto {X} desactivado." o "Rubro {X} activado." durante 4 segundos.
- **Efecto de desactivar:**
  - **Concepto inactivo:** no aparece al cargar gastos, al armar presupuestos ni en Seguimiento. Sí aparece en Detalle por Concepto y en Conceptos del rubro.
  - **Rubro inactivo:** no aparece en el formulario de concepto ni en los filtros. En los resúmenes por rubro, sus conceptos se cuentan en sus otros rubros activos, o en "SIN RUBRO" si no tienen ninguno.
- **Listados relacionados:**
  - `/conceptos` filtra por estado (Solo activos por defecto, Solo inactivos, o Activos e inactivos), por tipo (Todos, Egresos, Ingresos) y por rubro, y tiene buscador. Muestra los rubros de cada concepto y el total de conceptos.
  - `/rubros` filtra por Activos (por defecto), Inactivos o Todos.
- **Controles:** No hay restricción: se puede desactivar un concepto que está en el presupuesto del mes en curso.

---

## Módulo: Conceptos

---

### CU-07: Crear o editar un Concepto

- **Descripción:** El usuario crea un concepto (un ingreso o un egreso que se presupuesta y se carga) o lo modifica. Al editarlo también puede asignarle rubros.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. En `/conceptos`, el usuario hace clic en "Nuevo concepto" o en "Editar".
  2. Completa Nombre (obligatorio), Tipo (Egreso o Ingreso, Egreso por defecto) y Descripción (opcional).
  2b. Si es Egreso, puede marcar **"Es una deuda (se paga sí o sí)"** y, opcionalmente, el **Día de vencimiento** (1 a 31). Ver CU-29.
  3. Solo al **editar**, y si hay rubros activos, ve casillas para marcar los rubros del concepto.
  4. Hace clic en "Crear concepto" o "Guardar cambios".
  5. El sistema guarda el concepto y, al editar, reemplaza sus rubros por los marcados. Después vuelve a `/conceptos`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Concepto nuevo):* Los rubros se asignan después, editándolo o desde CU-06.
  - *A2 (Cancelar):* Vuelve sin guardar.
- **Controles:**
  - "El nombre es requerido." y "Maximo 150 caracteres." (descripción, máx. 500) **[P]**.
  - "Ya existe un concepto con ese nombre.": sin distinguir mayúsculas; al editar no se cuenta el propio concepto **[P]**. A diferencia de los rubros, no recorta espacios (ver **H-13**). La base tiene índice único por nombre, que distingue mayúsculas **[S]**.
  - Se puede cambiar el **Tipo** aunque el concepto ya tenga gastos (ver **H-06**).
  - Deuda: solo en egresos. Si se cambia a Ingreso o se desmarca la casilla, se borran la marca y el vencimiento **[P][S]**. "El día de vencimiento debe estar entre 1 y 31." **[P][S]**
- **Postcondiciones:** El concepto queda guardado en `Conceptos` y sus rubros en `ConceptoRubros`.

---

## Módulo: Presupuestos

---

### CU-08: Crear Presupuesto Mensual

- **Descripción:** El usuario arma el presupuesto de un mes con el importe previsto de cada concepto.
- **Actores:** Usuario autenticado
- **Precondiciones:** No existe presupuesto para ese mes.
- **Flujo Principal:**
  1. En `/presupuestos`, el usuario hace clic en "Nuevo presupuesto" y se abre `/presupuestos/nuevo` con el mes actual elegido.
  2. Elige Mes y Año (año: desde el anterior hasta el siguiente al actual). Al cambiarlos, el sistema verifica si el período ya existe.
  3. Puede hacer clic en "Copiar conceptos e importes del mes anterior". Se reemplaza la grilla y aparece "Se copiaron N conceptos del mes anterior. Revisa los importes antes de guardar."
  4. Puede agregar conceptos activos de a uno (selector agrupado en Ingresos y Egresos) o elegir "Todos los conceptos que faltan".
  5. Carga el importe previsto de cada concepto y puede quitar filas. Las deudas llevan la etiqueta "Deuda". Si alguna queda en $0, se avisa: "Hay deudas con importe en $0: así no van a figurar como pendientes."
  6. El panel **Totales** muestra Ingresos previstos, Egresos previstos y "Queda para ahorro". Si el balance es negativo avisa: "Los egresos previstos superan a los ingresos."
  7. Puede cargar una Observación (opcional).
  8. Hace clic en "Guardar presupuesto". El sistema guarda el presupuesto con sus detalles y vuelve a `/presupuestos`.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Período existente):* Aviso: "Ya existe un presupuesto para {Mes Año}. Para cambiarlo, abrilo desde el listado." Se ocultan el botón de copiar y el de guardar.
  - *A2 (Sin mes anterior):* "No existe presupuesto del mes anterior para arrastrar."
  - *E1 (Error al guardar):* "Error al guardar: {detalle}".
- **Controles:**
  - Período duplicado: se revisa al cambiar el mes y de nuevo al guardar ("Ya existe un presupuesto para {Mes} {Año}.") **[P]**. La base tiene índice único por (Año, Mes) **[S]**.
  - "Debe agregar al menos un concepto al presupuesto." **[P]**
  - No se puede agregar dos veces el mismo concepto: el selector solo ofrece los que faltan **[P]**.
  - Los importes no se validan: se admite 0 **[P]**.
- **Listado (`/presupuestos`):** Muestra Mes (con la etiqueta "este mes"), Observación y fecha de creación, y las acciones "Resumen" (abre CU-14 en ese mes) y "Ver y editar". Sin presupuestos aparece el botón "Crear el primero".
- **Postcondiciones:** El presupuesto queda en `PresupuestosMensuales` y sus detalles en `PresupuestosMensualesDetalle`.

---

### CU-09: Editar Presupuesto Mensual

- **Descripción:** El usuario cambia importes, agrega o quita conceptos o edita la observación de un presupuesto existente.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. En `/presupuestos`, el usuario hace clic en "Ver y editar" y se abre `/presupuestos/editar/{Id}` con el título "Presupuesto de {Mes Año}".
  2. El mes y el año no se pueden cambiar.
  3. El usuario modifica importes, agrega conceptos, quita filas y edita la observación. El panel de Totales se actualiza al momento.
  4. Hace clic en "Guardar presupuesto". El sistema actualiza los importes, agrega las filas nuevas, borra las quitadas y guarda la observación. Después vuelve a `/presupuestos`.
- **Controles:**
  - "Debe agregar al menos un concepto al presupuesto." **[P]**
  - El botón "Quitar" debería deshabilitarse si el concepto ya tiene gastos en ese mes, pero **la marca nunca se carga** y siempre está habilitado (ver **H-03**).
- **Postcondiciones:** Los detalles y la observación quedan actualizados.

---

## Módulo: Gastos

En la interfaz, "gasto" incluye **egresos e ingresos**. El tipo lo define el concepto.

---

### CU-10: Cargar un gasto (egreso o ingreso)

- **Descripción:** El usuario registra un movimiento real asociado a un concepto. El movimiento se suma al presupuesto del mes de su fecha.
- **Actores:** Usuario autenticado
- **Precondiciones:** Existe el presupuesto mensual del mes de la fecha del gasto.
- **Flujo Principal:**
  1. El usuario hace clic en "Cargar gasto": en Gastos (lleva `?mes=&anio=` del mes que está viendo), en Inicio, en el botón "Cargar" de la barra del celular, o en **"Pagar"** de una deuda en Inicio (lleva `?conceptoId=` y la deuda ya queda elegida con el importe propuesto).
  2. Se abre `/gastos/nuevo` con la fecha de hoy.
  3. Elige el Concepto en un buscador con texto ("Supermercado (egreso)"). Solo se ofrecen conceptos activos.
  4. El sistema muestra el contexto del presupuesto **del mes de la fecha**: "Quedan $X de $Y previstos para este concepto en el mes" con una barra de uso, o en rojo "Este concepto ya superó lo previsto por $X…". El aviso no impide guardar.
  4b. Si el concepto es una **deuda**, el importe se completa con **todo lo que falta pagar** en el mes y el texto dice "El importe propone el total que falta: $X". Si el usuario cambia el importe, el resto queda pendiente. Al cambiar de concepto o de fecha se vuelve a proponer, salvo que el usuario haya escrito otro importe. Si la deuda ya está pagada: "Esta deuda ya está pagada en {Mes Año}". Si el importe supera lo que falta: "Con este importe pagás $X más de lo que falta" (no bloquea). También se muestra "Vence el día N de cada mes" si corresponde.
  5. Elige la Fecha (el control no deja elegir días futuros), carga el Importe y, si quiere, una Descripción (máx. 500 caracteres).
  6. Hace clic en "Guardar gasto".
  7. El sistema busca el presupuesto del mes de la fecha y guarda el gasto con ese presupuesto. El servidor completa el `UsuarioId` con el usuario de la sesión.
  8. Vuelve a `/gastos` en el mes del gasto.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Concepto sin importe previsto):* "Este concepto no tiene importe previsto en el presupuesto del mes." Es una advertencia y deja guardar.
  - *A2 (Fecha en un mes sin presupuesto):* Se avisa y al guardar se bloquea con "No existe presupuesto para {Mes Año}. Creá el presupuesto de ese mes para poder guardar el gasto."
  - *A3 (Cancelar o Volver):* Vuelve a `/gastos` en el mes de la URL.
- **Controles:**
  - "Debe seleccionar un concepto." **[P]**
  - "El importe debe ser mayor a cero." **[P]**
  - Presupuesto del mes obligatorio **[P]**.
  - Fecha no futura: solo el atributo `max` del control; no se revisa al guardar **[P]** (ver **H-05**).
  - Descripción de hasta 500 caracteres: solo el `maxlength` del control **[P]**.
  - El `UsuarioId` lo asigna el servidor; no lo manda el navegador **[S]**.
- **Postcondiciones:** El gasto queda en `Gastos` con su `PresupuestoMensualId`, su `UsuarioId` y su `FechaCarga`.

---

### CU-11: Editar un gasto

- **Descripción:** El usuario cambia el concepto, la fecha, el importe o la descripción de un gasto. Puede ser un gasto que cargó otro usuario.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario hace clic en "Editar" de un gasto en `/gastos`, o en un movimiento de Inicio. Se abre `/gastos/editar/{Id}`.
  2. El contexto del presupuesto excluye el importe del propio gasto, para no contarlo dos veces.
  3. Modifica los datos y hace clic en "Guardar cambios".
  4. El sistema aplica los mismos controles de CU-10, vuelve a calcular el presupuesto según la fecha nueva y guarda. El usuario que cargó el gasto no cambia.
  5. Vuelve a `/gastos` en el mes del gasto.
- **Flujos Alternativos / Excepciones:** Los mismos de CU-10. Si el Id no existe, el formulario queda vacío.
- **Postcondiciones:** El gasto queda actualizado.

---

### CU-12: Listar y filtrar gastos

- **Descripción:** El usuario ve los movimientos de un mes agrupados por día, con totales y filtros.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario entra a `/gastos`. Por defecto ve el mes actual, o el mes de `?mes=&anio=` si vino desde el formulario.
  2. Cambia de mes con el selector de período. La lista se recarga sola.
  3. Puede filtrar en el momento por texto (concepto o descripción), por tipo (Todos, Egresos, Ingresos) y por usuario.
  4. Arriba ve las cifras Egresos, Ingresos y Movimientos ("N de M" si hay filtros), calculadas sobre lo filtrado.
  5. Los movimientos se agrupan por día ("Hoy", "Ayer", "Lunes 7 de diciembre") con el neto del día. Cada movimiento muestra concepto, usuario, descripción e importe (+ en ingresos, − en egresos), y las acciones Editar y Eliminar.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Mes sin movimientos):* "No hay movimientos cargados en {Mes Año}." con el botón "Cargar el primero".
  - *A2 (Los filtros no dejan nada):* "Ningún movimiento coincide con los filtros." con el botón "Quitar filtros".
  - *E1:* "No se pudieron cargar los gastos: …" o "No se pudieron cargar los usuarios: …".
- **Postcondiciones:** Solo consulta.

---

### CU-13: Eliminar un gasto

- **Descripción:** El usuario borra un gasto después de confirmarlo.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario hace clic en "Eliminar" de un movimiento en `/gastos`.
  2. Se abre el diálogo "¿Eliminar este gasto?" con el concepto, el importe, la fecha y el aviso "No se puede deshacer."
  3. Hace clic en "Eliminar gasto".
  4. El sistema borra el gasto, recarga la lista y muestra "Se eliminó el gasto de {Concepto} por $X." durante 4 segundos.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Cancelar):* No se borra nada.
  - *E1:* "No se pudo eliminar el gasto: …".
- **Controles:** Cualquier usuario puede borrar cualquier gasto (los datos son familiares).
- **Postcondiciones:** El gasto deja de existir en `Gastos`.

---

## Módulo: Reportes

Todos los reportes cargan el mes actual (o el año actual) al abrirse y se recargan al cambiar el período. No hay botón "Ver".

---

### CU-14: Ver Resumen Mensual

- **Descripción:** Muestra cómo vienen los ingresos y los egresos del mes contra lo presupuestado, por concepto o por rubro.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario entra a `/reportes/resumen-mensual` (también con `?mes=&anio=` desde el listado de presupuestos).
  2. El panel de balance muestra una frase ("Por ahora te sobran $X este mes", "Te sobraron…" o "Gastaste $X más de lo que ingresó…") y barras comparando Ingresos con Egresos.
  2b. Si el mes tiene deudas, la tabla **Deudas** muestra cada una con Previsto, Pagado, Falta y Estado (ver CU-29), y el total que falta pagar. En un mes ya terminado, lo que quedó sin pagar figura como **Impaga**.
  3. Vista **Por concepto** (por defecto). Las deudas llevan la etiqueta "Deuda". una tabla de Egresos y otra de Ingresos, cada una con "$real de $previsto previstos". Columnas: Concepto, Real, Previsto, barra Usado o Cobrado (con marca en el 100 %) y Diferencia en lenguaje simple ("$X libres", "$X de más", "+$X", "−$X", "Justo"). **Solo se listan los conceptos con movimientos en el mes.**
  4. Vista **Por rubro**: Rubro (enlace a CU-18), Egresos, Previsto, barra Usado, Ingresos y Balance, con una fila de totales.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Mes sin presupuesto):* "No hay presupuesto cargado para {Mes Año}. Cargalo para poder ver el resumen." con el botón "Ir a presupuestos".
  - *A2 (Presupuesto sin movimientos):* "Todavía no hay movimientos cargados en {Mes}."
  - *E1:* "No se pudo cargar el resumen: …".
- **Postcondiciones:** Solo consulta.

---

### CU-15: Ver Comparativo Anual

- **Descripción:** Muestra los 12 meses de un año: previsto contra real de ingresos, egresos y balance, y el desvío.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario entra a `/reportes/comparativo-anual` y cambia de año con el selector (sin límite de rango).
  2. Las cifras muestran Ingresos del año, Egresos del año, Balance real y "Meses con presupuesto: N de 12".
  3. La tabla tiene una fila por mes con Ingresos (Previsto/Real), Egresos (Previsto/Real), Balance (Previsto/Real) y Desvío (balance real − previsto), y una fila de Total. Los meses sin presupuesto dicen "Sin presupuesto".
  4. Colores: rojo si los egresos superaron lo previsto; ámbar si se cobró menos de lo previsto.
  5. Si el año tiene deudas (CU-29), aparece el panel **Deudas del año**:
     - Cifras de los meses cerrados: Deudas previstas, Pagado dentro del mes (%), Quedó impago (cantidad de deudas y de meses) y Meses sin impagas (N de M; si el mes actual tiene deudas, su % pagado "en curso").
     - Barras por mes: la altura es lo previsto en deudas; verde lo pagado en el mes, rojo rayado lo impago (mes cerrado) o vencido (mes en curso) y punteado lo que falta pagar sin vencer. Arriba, el % pagado (rojo si el mes cerró con impagas). Al pasar el mouse o con Tab se ven los montos.
     - Cumplimiento por deuda: una fila por deuda y una columna por mes con presupuesto. ✓ pagada, ✕ impaga, ! vencida, ½ pago parcial, punteado pendiente, gris no prevista. Al final, la cantidad de impagas y la racha de impagas seguidas (si son 2 o más).
     - La tabla suma la columna **Deudas** con el % pagado dentro del mes y la cantidad de impagas ("en curso" o "por venir" si el mes no cerró).
     - Lo pagado de más en una deuda no compensa lo que falta en otra.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Año sin presupuestos):* "No hay presupuestos cargados en {Año}."
  - *A2 (Año sin deudas):* no se muestran el panel ni la columna Deudas.
- **Postcondiciones:** Solo consulta.

---

### CU-16: Ver Aporte por Usuario

- **Descripción:** Muestra cuánto ingresó y cuánto gastó cada integrante en el mes, según lo que cargó cada uno.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario entra a `/reportes/aporte-usuario`.
  2. Las cifras muestran Ingresos del mes, Egresos del mes y Balance.
  3. La tabla **Por integrante** tiene Ingresos, Egresos, Neto, barra "Parte de los egresos" (porcentaje del total) y Movimientos.
  4. Un gráfico de barras compara ingresos y egresos por integrante.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Mes sin movimientos):* "No hay movimientos registrados en {Mes Año}."
- **Postcondiciones:** Solo consulta.

---

### CU-17: Ver Resumen por Rubro

- **Descripción:** Muestra ingresos, egresos y balance real del mes, agrupados por rubro.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario entra a `/reportes/resumen-rubros` (también desde "Ver todos" en Inicio).
  2. Las cifras muestran Ingresos, Egresos y Balance.
  3. La tabla tiene Rubro, Ingresos, Egresos y Balance, con una fila de Total. El nombre del rubro es un enlace a CU-18 filtrado por ese rubro y ese mes; "SIN RUBRO" no tiene enlace.
- **Reglas:** Un concepto suma en **cada** rubro activo que tenga, por lo que la suma de los rubros puede superar el total del mes. Un concepto sin rubros activos va a "SIN RUBRO". Solo se consideran los conceptos que están en el presupuesto del mes.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Mes sin presupuesto):* "No hay presupuesto cargado para {Mes Año}." con el botón "Ir a presupuestos".
- **Postcondiciones:** Solo consulta.

---

### CU-18: Ver Detalle por Concepto

- **Descripción:** Muestra todos los movimientos de un concepto en el mes, contra lo previsto.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario entra a `/reportes/detalle-concepto`, directamente o desde un rubro (`?rubroId=&mes=&anio=`).
  2. Puede elegir un Rubro. El selector de Concepto se reduce a los conceptos de ese rubro. Se listan conceptos **activos e inactivos**, agrupados en Ingresos y Egresos.
  3. Al elegir un concepto, el detalle se carga solo.
  4. Las cifras muestran Previsto, Real y Disponible (o Excedido), con una barra de uso.
  5. La tabla **Movimientos** tiene Fecha, Cargado por, Descripción e Importe, con una fila de Total.
  6. Al cambiar de mes se recarga si hay un concepto elegido.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin concepto elegido):* "Elegí un concepto para ver sus movimientos del mes."
  - *A2 (Rubro sin conceptos):* "El rubro elegido no tiene conceptos asignados."
  - *A3 (Sin movimientos):* "No hay movimientos de este concepto en {Mes Año}."
- **Cambio respecto de la v1.0:** Se quitaron el botón "Ver Detalle", el gráfico de dona por usuario y el cambio de vista Tabla / Por Usuario.
- **Postcondiciones:** Solo consulta.

---

### CU-26: Ver Egresos por Rubro *(nuevo)*

- **Descripción:** Muestra en un gráfico de dona en qué rubros se fue la plata del mes.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario entra a `/reportes/dona-egresos-rubros` (menú Reportes, "Egresos por rubro").
  2. El sistema toma los rubros con egresos reales mayores a cero en el mes y los ordena de mayor a menor.
  3. El panel **Distribución** muestra la dona. Si hay más de 8 rubros, los 7 mayores llevan color propio y el resto se agrupa en "Otros".
  4. El panel **Detalle** tiene Rubro (con su color, y enlace a CU-18), Egresos y Parte (%), con una fila de Total al 100 %.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin egresos en el mes):* "No hay egresos registrados en {Mes Año}."
- **Reglas:** Las mismas de CU-17 (un concepto con varios rubros suma en cada uno).
- **Postcondiciones:** Solo consulta.

---

## Módulo: Administración

---

### CU-19: Activar / desactivar usuarios

- **Descripción:** Desde `/usuarios` se ve a los integrantes registrados y se puede activar o desactivar a cada uno.
- **Actores:** Usuario autenticado. No hay rol de administrador: cualquier usuario puede hacerlo.
- **Flujo Principal:**
  1. El usuario entra a `/usuarios` (menú Configuración, "Usuarios").
  2. El sistema lista Nombre, Email, "Ingresa con" (Google, o Email y contraseña), Alta y Estado.
  3. El usuario hace clic en "Desactivar" o "Activar".
  4. El sistema invierte `Activo` y muestra "{Nombre} quedó activo." o "{Nombre} quedó inactivo."
- **Flujos Alternativos / Excepciones:**
  - *A1 (Sin usuarios):* "Todavía no hay usuarios registrados."
- **Controles:**
  - Nada impide que un usuario se desactive a sí mismo (`MejorasCU.md` C-01).
  - **Desactivar no tiene efecto en el acceso:** ni el login local ni el de Google revisan `Activo` (ver **H-01**).
- **Postcondiciones:** El campo `Activo` del usuario queda actualizado.

---

## Módulo: Presupuesto Personal

Son objetivos propios de cada usuario (ahorros, cuotas, pagos). Solo los ve quien los creó y no afectan el presupuesto familiar. Todas las consultas del servidor filtran por el usuario de la sesión **[S]**.

---

### CU-20: Crear Presupuesto Personal

- **Descripción:** El usuario crea un objetivo para un mes y un año.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. En `/presupuesto-personal`, el usuario hace clic en "Nuevo objetivo" y se abre `/presupuesto-personal/nuevo`.
  2. Elige Mes y Año (año: desde el anterior hasta el siguiente al actual).
  3. Completa Nombre (obligatorio, máx. 100), Descripción (opcional, máx. 500), Monto objetivo (obligatorio) y Monto acumulado (opcional, 0 por defecto).
  4. Hace clic en "Crear presupuesto personal".
  5. El sistema lo guarda con el usuario de la sesión, `Estado = Activo` y la fecha de creación, y vuelve al listado.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Nombre repetido en el período):* Al cambiar el mes o el año con un nombre ya escrito aparece el aviso "Ya tenés un presupuesto personal con ese nombre en {Mes Año}." (no bloquea). Al guardar, se bloquea con "Ya existe un presupuesto personal con ese nombre para este período."
  - *E1:* "Error al guardar: …".
- **Controles:**
  - "El nombre es obligatorio." **[P]**
  - "El monto objetivo debe ser mayor a cero." **[P]**
  - Nombre único por usuario, mes y año, sin distinguir mayúsculas **[P]**. La base tiene índice único por (usuario, nombre, año, mes), que distingue mayúsculas **[S]**.
  - El `UsuarioId` y el estado inicial los pone el servidor **[S]**.
- **Postcondiciones:** El objetivo queda en `PresupuestosPersonales`, en estado Activo.

---

### CU-21: Editar Presupuesto Personal

- **Descripción:** El usuario cambia el nombre, la descripción, los montos o el estado de uno de sus objetivos.
- **Actores:** Usuario autenticado (dueño del objetivo)
- **Flujo Principal:**
  1. En el listado, el usuario hace clic en "Editar" y se abre `/presupuesto-personal/editar/{Id}`.
  2. Modifica Nombre, Descripción, Monto objetivo, Monto acumulado y Estado (Activo, Completado o Cancelado). **El mes y el año no se pueden cambiar** (el selector no aparece al editar).
  3. Hace clic en "Guardar cambios". El sistema guarda y vuelve al listado.
- **Flujos Alternativos / Excepciones:**
  - *A1 (No existe o es de otro usuario):* El formulario muestra "Presupuesto no encontrado." No redirige.
- **Controles:** Los mismos de CU-20. Además, el servidor solo actualiza el objetivo si es del usuario de la sesión ("No puedes editar un presupuesto que no te pertenece.") **[S]**.
- **Postcondiciones:** El objetivo queda actualizado, con su fecha de actualización.

---

### CU-22: Eliminar Presupuesto Personal

- **Descripción:** El usuario borra uno de sus objetivos después de confirmarlo.
- **Actores:** Usuario autenticado (dueño)
- **Flujo Principal:**
  1. El usuario hace clic en "Eliminar" de un objetivo.
  2. Se abre el diálogo "¿Eliminar este objetivo?" con el nombre, el período y el aviso "No se puede deshacer."
  3. Hace clic en "Eliminar objetivo". El sistema lo borra y recarga la lista.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Cancelar):* No se borra nada.
  - *E1 (No existe o es de otro usuario):* "No se pudo eliminar el presupuesto."
- **Controles:** Solo se borra si es del usuario de la sesión **[S]**. El objetivo no tiene registros dependientes.
- **Postcondiciones:** El objetivo deja de existir.

---

### CU-23: Registrar avance en Presupuesto Personal

- **Descripción:** El usuario actualiza cuánto lleva juntado o pagado de un objetivo.
- **Actores:** Usuario autenticado (dueño)
- **Precondiciones:** El objetivo está en estado Activo ("En curso"). El botón no aparece en objetivos completados o cancelados.
- **Flujo Principal:**
  1. El usuario hace clic en "Registrar avance" de un objetivo.
  2. Se abre un diálogo con el nombre, el objetivo y el campo "Monto acumulado hasta hoy", precargado con el valor actual. Se ingresa el **total**, no el incremento.
  3. Hace clic en "Guardar avance". El sistema guarda el monto y la fecha de actualización, recarga la lista y cierra el diálogo.
  4. La tarjeta muestra el monto, la barra de progreso (tope 100 %) y "Faltan $X" u "Objetivo alcanzado".
- **Flujos Alternativos / Excepciones:**
  - *A1 (Monto negativo):* "El monto no puede ser negativo." y no guarda.
  - *A2 (Llega al objetivo):* El estado **no** cambia solo ni se sugiere cambiarlo. Para marcarlo como Completado hay que editarlo (CU-21).
- **Controles:** Monto ≥ 0 **[P]**. El servidor solo verifica que el objetivo sea del usuario **[S]**: no valida el monto ni el estado.
- **Postcondiciones:** `MontoActual` queda actualizado.

---

### CU-24: Copiar presupuestos personales del mes anterior

- **Descripción:** El usuario copia sus objetivos del mes anterior al mes que está viendo, con el monto acumulado en 0.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. En `/presupuesto-personal` (vista "Un mes"), el usuario elige el mes destino con el selector de período.
  2. Hace clic en "Copiar del mes anterior" (el botón muestra "Copiando…" mientras trabaja).
  3. El sistema calcula el mes anterior (enero pasa a diciembre del año anterior) y copia cada objetivo cuyo nombre no exista ya en el mes destino. Copia nombre, descripción y monto objetivo, con `MontoActual = 0` y estado Activo.
  4. Muestra "Se copiaron N presupuesto(s) del mes anterior." y recarga la lista.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Nada para copiar, o todos ya existen):* "No hay presupuestos de {Mes Año anterior} para copiar, o ya existen todos en {Mes Año}."
  - *A2 (Vista "Año completo"):* Copia al **mes actual** del año que se está viendo y muestra un mensaje genérico (ver **H-11**).
- **Postcondiciones:** Los objetivos copiados quedan en el mes destino. Los que ya existían no se tocan.

#### Pantalla de listado (`/presupuesto-personal`)

- Filtra por **Un mes** (por defecto, el mes actual) o **Año completo**, con el selector de período.
- Cada objetivo se muestra en una tarjeta con nombre, estado (En curso, Completado o Cancelado), descripción, "$acumulado de $objetivo", barra de progreso y "Faltan $X" (en la vista anual, también el mes).
- Debajo hay dos gráficos de los **últimos 6 meses**: "Evolución" (objetivo contra acumulado) y "Pagado contra ingresos". El segundo compara lo acumulado en los objetivos con los ingresos que **cargó el propio usuario**.
- Sin objetivos en el período: "No tenés objetivos en este período. Creá uno o copiá los del mes anterior."

---

## Módulo: Seguimiento de Gastos

---

### CU-25: Ver Seguimiento de Gastos

- **Descripción:** El usuario elige un grupo de conceptos y compara mes a mes lo presupuestado con lo gastado por toda la familia en los últimos 3, 6 o 12 meses. La selección se guarda para la próxima visita.
- **Actores:** Usuario autenticado
- **Flujo Principal:**
  1. El usuario entra a `/seguimiento-gastos` (menú Día a día, "Seguimiento de gastos").
  2. El sistema lista los conceptos activos agrupados en Egresos e Ingresos, con un buscador y los botones "Todos" y "Ninguno" en cada grupo.
  3. Si el usuario ya tenía una selección guardada, la marca y muestra el resultado al momento. La cantidad de meses por defecto es 6.
  4. Al marcar o desmarcar un concepto, usar Todos o Ninguno, o cambiar 3, 6 o 12 meses, el sistema **guarda la selección y recalcula al instante**. No hay botón "Ver Seguimiento".
  5. El resultado muestra:
     - Una frase: "En los últimos N meses gastaste $X de $Y presupuestados", y "Te pasaste por…" o "Te quedan… sin usar" con el porcentaje.
     - Los nombres de los conceptos elegidos.
     - La tabla **Mes a mes** (del más reciente al más antiguo; el mes actual lleva la etiqueta "en curso") con Presupuestado, Gastado, Diferencia y barra de uso.
     - El gráfico **Evolución** con las series Previsto y Gastado. Los puntos de los meses excedidos se marcan en rojo.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Ningún concepto marcado):* "Elegí uno o más conceptos para ver cuánto presupuestaste y cuánto gastaste en los últimos N meses." La selección vacía también se guarda.
  - *A2 (Sin conceptos activos):* "Todavía no tenés conceptos activos…" con el botón "Ir a conceptos".
  - *A3 (Meses sin presupuesto):* Esos meses suman 0 en ambas series. Si no hay presupuesto en todo el período: "No hay presupuesto cargado para estos conceptos en el período."
  - *E1:* "No se pudieron cargar los conceptos: …" o "No se pudo calcular el seguimiento: …".
- **Controles:** La configuración se guarda por usuario: una fila por usuario en `SeguimientosGastos` **[S]**. Si se guardó una cantidad de meses que no es 3, 6 ni 12, se usa 6 **[P]**.
- **Postcondiciones:** La selección queda guardada para el usuario.

---

## Módulo: Deudas

---

### CU-29: Controlar las deudas del mes *(nuevo)*

- **Descripción:** Algunos egresos no son un límite de gasto sino una **deuda**: hay que pagarlos completos en el mes (cuota, alquiler, tarjeta). La app informa cuánto falta pagar de cada una y, si el mes termina sin pagarla, la deja registrada como impaga en ese mes.
- **Actores:** Usuario autenticado
- **Precondiciones:** El concepto está marcado como deuda (CU-07) y tiene un importe mayor a 0 en el presupuesto del mes (CU-08 y CU-09).
- **Reglas:**
  - **Pendiente** = importe previsto de la deuda en el presupuesto del mes − pagos cargados en ese presupuesto (gastos de ese concepto). Nunca es negativo.
  - **Estado**, en este orden:
    1. **Pagada:** no falta nada.
    2. **Impaga:** el mes ya terminó y quedó saldo.
    3. **Vencida:** el mes está en curso, tiene día de vencimiento y ese día ya pasó.
    4. **Pago parcial:** se pagó una parte.
    5. **Pendiente:** no se pagó nada.
  - Lo impago **no se arrastra** al mes siguiente, porque el presupuesto de ese mes ya incluye el acumulado. Solo se informa en el resumen de su mes y en un aviso de Inicio.
  - Cada pago cuenta en el mes de su fecha, como cualquier gasto.
  - Si el día de vencimiento no existe en el mes (por ejemplo 31 en febrero), vence el último día.
  - Las deudas con importe previsto en 0 no se listan.
- **Flujo Principal:**
  1. En Inicio, el usuario ve el panel **Deudas del mes** (CU-27).
  2. Hace clic en **"Pagar"** de una deuda: se abre "Cargar gasto" con la deuda elegida y el total pendiente como importe (CU-10).
  3. Confirma (o cambia el importe para pagar una parte) y guarda.
  4. La deuda pasa a **Pagada** o **Pago parcial**.
- **Flujos Alternativos / Excepciones:**
  - *A1 (Termina el mes sin pagar):* La deuda queda **Impaga** en el Resumen Mensual de ese mes (CU-14), y en Inicio aparece el aviso del mes anterior.
  - *A2 (El mes no tiene presupuesto):* No hay deudas que mostrar.
- **Controles:** La marca de deuda solo vale en egresos y el día de vencimiento va de 1 a 31 **[P][S]**. El cálculo del pendiente lo hace el servidor (`PresupuestoService.GetDeudasAsync`) **[S]**. Se puede pagar de más: se avisa pero no se bloquea **[P]**.
- **Postcondiciones:** Solo consulta. Los pagos se registran como gastos (CU-10).

---

## Resumen de controles por capa

| Control | Pantalla | Servidor |
|---|---|---|
| Sesión obligatoria en pantallas y API | ✔ | ✔ |
| Lista blanca de emails (registro, login, Google) | — | ✔ |
| Usuario inactivo no puede ingresar | — | ✘ (H-01) |
| `returnUrl` solo local | — | ✘ (H-02) |
| Nombre de rubro o concepto único | ✔ (sin distinguir mayúsculas) | ✔ (índice único; distingue mayúsculas) |
| Presupuesto mensual único por mes | ✔ | ✔ (índice único) |
| Presupuesto con al menos un concepto | ✔ | ✘ |
| No quitar del presupuesto un concepto con gastos | ✘ (H-03) | ✘ |
| Gasto: concepto, importe > 0, presupuesto del mes | ✔ | ✘ |
| Gasto: fecha no futura | Parcial (solo `max`) | ✘ |
| Gasto: `UsuarioId` desde la sesión | — | ✔ |
| No cambiar el tipo de un concepto con gastos | ✘ | ✘ (H-06) |
| Deuda solo en egresos; vencimiento entre 1 y 31 | ✔ | ✔ |
| Presupuesto personal: nombre obligatorio y objetivo > 0 | ✔ | ✘ |
| Presupuesto personal: nombre único por mes | ✔ | ✔ (índice único; distingue mayúsculas) |
| Concepto no repetido dentro de un presupuesto | ✔ | ✔ (índice único) |
| Presupuesto personal: solo el dueño ve, edita o borra | — | ✔ |
| Avance ≥ 0 | ✔ | ✘ |
| No desactivarse a sí mismo | ✘ | ✘ |

Como la interfaz corre en el navegador (WebAssembly), un usuario con sesión puede llamar a la API directamente y saltear los controles que solo existen en la pantalla (ver **H-07**).

---

## Hallazgos (defectos y riesgos detectados en la revisión del 2026-12-09)

No se corrigieron en el código. Están ordenados por prioridad.

| ID | Prioridad | CU | Hallazgo | Dónde |
|---|---|---|---|---|
| H-01 | Alta | CU-02, CU-03, CU-19 | Un usuario **desactivado sigue pudiendo ingresar**: ni `PasswordSignInAsync` ni el callback de Google revisan `Activo`. Desactivar usuarios hoy no tiene efecto. | `Controllers/AuthController.cs` |
| H-02 | Media | CU-02, CU-03 | **Redirección abierta**: `returnUrl` se usa en `Redirect()` sin comprobar que sea local (`Url.IsLocalUrl` / `LocalRedirect`). Un enlace `/login?returnUrl=https://otro-sitio` lleva al usuario a otro sitio después de ingresar. | `AuthController.Login`, `GoogleCallback` |
| H-03 | Media | CU-09 | `DetalleVM.TieneGastos` nunca se carga, así que "Quitar" siempre está habilitado. Si se quita un concepto con gastos, esos gastos dejan de aparecer en el Resumen Mensual, en Inicio y en los resúmenes por rubro de ese mes, porque esos reportes se arman desde los detalles del presupuesto. El Comparativo Anual sí los cuenta, así que los totales no coinciden entre reportes. | `PresupuestoForm.razor` |
| H-04 | ~~Media~~ **Resuelto (v2.1)** | CU-10 | Ahora el saldo se calcula con el mes de la fecha y el aviso de mes sin presupuesto ya no contradice al bloqueo. Problema original: en un gasto nuevo, el contexto del presupuesto usa el mes de la URL (`?mes=&anio=`), pero la fecha arranca en hoy. Si el usuario venía viendo otro mes, ve el saldo de ese mes y el gasto se guarda en el mes actual. Además, la advertencia de mes sin presupuesto dice "Podrá guardar el gasto…", pero después el guardado se bloquea. | `GastoForm.razor` |
| H-05 | Baja | CU-10, CU-11 | La fecha futura solo se limita con el atributo `max` del control; al guardar no se revisa. | `GastoForm.razor` |
| H-06 | Media | CU-07 | Se puede cambiar el **Tipo** (Ingreso ↔ Egreso) de un concepto que ya tiene gastos, y eso cambia todos los reportes históricos. `ConceptoService.TieneGastosAsync` existe pero no se usa. | `ConceptoForm.razor` |
| H-07 | Baja | Varios | Las validaciones de negocio están solo en la pantalla. La API acepta, por ejemplo, gastos con importe 0 o sin presupuesto válido, o avances negativos. Los nombres duplicados que solo difieren en mayúsculas pasan el índice de la base. | `Api/ApiEndpoints.cs`, servicios |
| H-08 | Baja | CU-06 | Con un `RubroId` inexistente, la pantalla queda en "Cargando rubro…" sin fin (`MejorasCU.md` I-02, sigue igual). | `RubroConceptos.razor` |
| H-09 | Media | CU-19 | Cualquier usuario puede desactivar a otro o a sí mismo; no hay rol de administrador (`MejorasCU.md` C-01 y C-05, siguen igual). Hoy no tiene efecto por H-01. Al corregir H-01, conviene impedir antes la auto-desactivación. | `UsuarioList.razor`, `UsuarioService` |
| H-10 | Baja | CU-04 | El cierre de sesión se hace por GET sin token antifalsificación, así que otro sitio puede cerrar la sesión del usuario. La ruta POST protegida existe pero no se usa. | `MainLayout.razor`, `AuthController` |
| H-11 | Baja | CU-24 | En la vista "Año completo", "Copiar del mes anterior" copia al mes **actual** del año que se está viendo y muestra un mensaje genérico. Puede confundir si el año visto no es el actual. | `PresupuestoPersonalList.razor` |
| H-12 | Baja | CU-03, CU-19 | Al vincular Google a una cuenta local existente no se carga `GoogleId`, así que Usuarios muestra "Email y contraseña". Además, `google-login` no conserva el `returnUrl`. | `AuthController.GoogleCallback` |
| H-13 | Baja | CU-07 | La validación de nombre de concepto no recorta espacios y el formulario no hace `Trim()` al guardar: "Luz" y "Luz " pueden coexistir. En rubros sí se recorta. | `ConceptoService.ExisteNombreAsync`, `ConceptoForm.razor` |

---

## Cambios respecto de la versión 1.0

- **Stack:** de Blazor Server + SQLite a Blazor WebAssembly + API + PostgreSQL.
- **CU-01:** el registro ahora es un POST a `/auth/registro`, validado en el servidor. Ya no existe `/auth/login-directo`.
- **CU-04:** el cierre de sesión es un enlace GET, no un POST con token.
- **CU-08 y CU-09:** se agregaron "Todos los conceptos que faltan", el panel de Totales y la validación de al menos un concepto. Copiar sin mes anterior ahora muestra un error. "Quitar" no se bloquea (H-03).
- **CU-10 a CU-13:** se agregaron el buscador de conceptos, la agrupación por día, los filtros al instante (tipo, texto, usuario) y el selector de período. Cambiaron los textos.
- **CU-14 a CU-18:** los reportes se cargan solos, sin botón. CU-16 usa una tabla en lugar de tarjetas. CU-18 ya no tiene la dona por usuario ni el cambio de vista.
- **CU-21:** el mes y el año no se pueden editar, y si el objetivo no existe se muestra el error en el formulario.
- **CU-22:** se quitó la excepción de registros dependientes porque no existen.
- **CU-23:** no hay sugerencia de pasar a Completado.
- **CU-25:** se recalcula y se guarda en cada cambio, sin el botón "Ver Seguimiento". Se agregaron la tabla mes a mes y el resumen.
- **CU-19:** se movió a su módulo. Se aclaró que desactivar no impide ingresar.
- **Nuevos:** CU-26 (Egresos por rubro), CU-27 (Inicio) y CU-28 (activar o desactivar conceptos y rubros).

---

*Mantener este documento actualizado ante cualquier cambio funcional. Ante una diferencia con el código, manda el código: corregir el documento o registrar un hallazgo.*
