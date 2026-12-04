# Deploy de SAGF en Render (plan gratuito)

La app se publica como contenedor Docker en Render, con la base de datos en Neon.
Render toma el código de GitHub (`ctorres05/Gastos`, rama `main`) y hace el deploy solo cada vez que se sube un cambio.

## Limitaciones del plan gratuito

- A los **15 minutos sin uso** el servicio se apaga. La primera visita después tarda unos 30 a 60 segundos en cargar; después va normal.
- 750 horas gratis por mes (alcanza para un servicio prendido todo el mes).
- 512 MB de RAM.
- Las sesiones **no** se pierden al apagarse: las claves de la cookie se guardan en Neon (tabla `DataProtectionKeys`).

## 1. Crear el servicio

1. Entrar a https://render.com con la cuenta de GitHub.
2. **New → Web Service** → elegir el repo `ctorres05/Gastos` (darle permiso a Render si lo pide).
3. Completar:
   - **Name**: `sagf` (define la URL: `https://sagf.onrender.com`; si está ocupado, Render agrega un sufijo).
   - **Language**: Docker (lo detecta por el `Dockerfile`).
   - **Branch**: `main`.
   - **Region**: la más cercana a Neon (por ejemplo, Ohio o Virginia si Neon está en `us-east`).
   - **Instance Type**: **Free**.
4. En **Environment Variables** cargar:

| Variable | Valor |
|---|---|
| `ConnectionStrings__DefaultConnection` | Connection string de Neon (la misma que usa Cloud Run) |
| `Authentication__Google__ClientId` | Client ID de Google OAuth |
| `Authentication__Google__ClientSecret` | Secret de Google OAuth |

No hace falta `PORT`: Render la define y la app la usa sola.
`EmailsAutorizados` ya viene en `appsettings.json`; solo se carga por variable (`EmailsAutorizados__0`, `__1`, ...) si se quiere cambiar la lista.

5. **Create Web Service**. El primer deploy tarda unos minutos; se sigue en la pestaña **Logs** hasta ver `Now listening on: http://[::]:10000`.

## 2. Habilitar el login con Google en la nueva URL

1. Google Cloud Console → **APIs y servicios → Credenciales** → abrir el cliente OAuth de SAGF.
2. En **URIs de redireccionamiento autorizados** agregar `https://<tu-servicio>.onrender.com/signin-google`.
3. (Opcional) En **Orígenes de JavaScript autorizados** agregar `https://<tu-servicio>.onrender.com`.
4. Guardar. Puede tardar unos minutos en aplicarse.

## 3. Probar

- Abrir `https://<tu-servicio>.onrender.com` desde la compu y desde el celular.
- Entrar con usuario y contraseña y con Google.
- En el celular se puede usar **Agregar a la pantalla de inicio** para tenerla como app.

## 4. Apagar Cloud Run (cuando Render funcione bien)

Para no tener dos versiones publicadas ni riesgo de cobros: Google Cloud Console → Cloud Run → servicio de SAGF → **Eliminar**. Opcionalmente, borrar también las imágenes de Artifact Registry.

## Problemas comunes

| Síntoma | Causa / solución |
|---|---|
| `redirect_uri_mismatch` al entrar con Google | Falta la URI `/signin-google` de Render en Google Cloud Console (paso 2). |
| La página tarda casi un minuto en abrir | El servicio estaba apagado por inactividad; es normal en el plan gratuito. |
| Error de conexión a la base en los Logs | Revisar `ConnectionStrings__DefaultConnection` (doble guion bajo). |
