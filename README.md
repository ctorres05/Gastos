# SAGF - Sistema de Administración de Gastos Familiares

## ?? Inicio Rápido

### ? SIMPLEMENTE EJECUTA

**Un solo archivo para TODO:**
```cmd
SAGF.bat
```

Haz doble clic y selecciona lo que quieres hacer:

1. **Iniciar** - Inicia rápido
2. **Iniciar con Setup Completo** - Primera vez
3. **Compilar** - Solo compila
4. **Limpiar** - Limpia temporales
5. **Restaurar Dependencias** - Restaura paquetes
6. **Ver Estado** - Verifica todo
7. **Configurar HTTPS** - Genera certificado
8. **Abrir Navegador** - Abre la app
0. **Salir**

---

## ?? Migración desde Otra Máquina

Si el proyecto estaba en otra máquina y lo moviste a `C:\Proyectos NET\GastosCT\BlazorApp1_Gtos`:

### ? Lo que se hizo automáticamente:
- ? Detectamos la nueva ruta
- ? Actualizamos los scripts batch
- ? Verificamos el certificado HTTPS
- ? Validamos la base de datos

### ?? Solo necesitas ejecutar:

```cmd
INICIAR.bat
```

O si es la primera vez en esta máquina:

```cmd
IniciarSAGF_Setup.bat
```

### ?? Rutas Actualizadas:

| Antes | Ahora |
|-------|-------|
| `D:\Programas\GastosCT\BlazorApp1_Gtos` | `C:\Proyectos NET\GastosCT\BlazorApp1_Gtos` |
| Target: .NET 10.0 | Target: .NET 9.0 |

---

- **.NET 9 SDK** - [Descargar](https://dotnet.microsoft.com/download)
- **Visual Studio 2022+** o **VS Code**
- Navegador web moderno

---

## ?? Acceso a la Aplicación

- **URL Principal:** https://localhost:7120
- **URL Alternativa (HTTP):** http://localhost:5289

---

## ?? Solución de Problemas

### Error: "La conexión no es privada"

**Solución:**

1. Ejecuta como **Administrador**:
   ```powershell
   dotnet dev-certs https --trust
   ```

2. O ejecuta:
   ```cmd
   ConfigurarHTTPS.bat
   ```

3. Limpia el navegador:
   - Borra caché y cookies de `localhost:7120`
   - Cierra todas las pestañas abiertas de la aplicación
   - Reinicia el navegador

4. Si persiste, ejecuta:
   ```powershell
   dotnet dev-certs https --clean
   dotnet dev-certs https --trust
   ```

### Error: "Puerto ya en uso"

El puerto 7120 o 5289 ya está ocupado:

```powershell
# Busca qué proceso usa el puerto
netstat -ano | findstr :7120
netstat -ano | findstr :5289

# Mata el proceso (reemplaza PID)
taskkill /PID <PID> /F
```

### Error: "Base de datos no encontrada"

```bash
dotnet ef database update
```

### Build Failure

Limpia y reconstruye:
```bash
dotnet clean
dotnet build
```

---

## ?? Estructura del Proyecto

```
BlazorApp1_Gtos/
??? Components/          # Componentes Blazor (UI)
??? Data/               # Contexto de base de datos
??? Models/             # Modelos de datos
??? Services/           # Lógica de negocio
??? Controllers/        # API controllers
??? Properties/         # Configuración de ejecución
??? appsettings.json    # Configuración
??? Program.cs          # Punto de entrada
```

---

## ??? Comandos Útiles

```bash
# Desarrollar
dotnet run

# Compilar
dotnet build

# Tests
dotnet test

# Publicar
dotnet publish -c Release

# Migraciones
dotnet ef migrations add NombreMigracion
dotnet ef database update
dotnet ef database drop
```

---

## ?? Autenticación

La aplicación soporta:
- Autenticación local (Usuario/Contraseña)
- Google OAuth (si está configurado)

---

## ?? Soporte

Para reportar problemas, visita: https://github.com/ctorres05/Gastos

---

**Última actualización:** Junio 2026
