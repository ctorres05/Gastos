@echo off
@echo off
REM ============================================================
REM   SAGF - Sistema de Administracion de Gastos Familiares
REM   Script Unificado - TODO en uno
REM   PORTABLE - Funciona desde cualquier ubicacion
REM ============================================================

setlocal enabledelayedexpansion
color 0A
title SAGF - Sistema Integrado

REM Detectar directorio del script
set "SCRIPT_DIR=%~dp0"
set "PROJECT_DIR=%SCRIPT_DIR%BlazorApp1_Gtos"

cd /d "%PROJECT_DIR%"

if not exist "BlazorApp1_Gtos.csproj" (
    echo [ERROR] No se encuentra BlazorApp1_Gtos.csproj
    echo Asegurate de ejecutar este script desde la carpeta raiz
    pause
    exit /b 1
)

echo.
echo ============================================================
echo   SAGF - Sistema de Administracion de Gastos Familiares
echo ============================================================
echo.
echo Opciones disponibles:
echo.
echo   1. Iniciar (Sin recompilacion - MAS RAPIDO)
echo   2. Iniciar con Setup Completo (Primera vez)
echo   3. Compilar Solo
echo   4. Limpiar
echo   5. Restaurar Dependencias
echo   6. Ver Estado del Sistema
echo   7. Configurar Certificado HTTPS
echo   8. Abrir Navegador
echo.
echo   0. Salir
echo.

set /p OPCION="Selecciona una opcion (0-8): "

if "%OPCION%"=="1" (
    call :iniciar_rapido
    goto end
)

if "%OPCION%"=="2" (
    call :setup_completo
    goto end
)

if "%OPCION%"=="3" (
    call :compilar
    goto end
)

if "%OPCION%"=="4" (
    call :limpiar
    goto end
)

if "%OPCION%"=="5" (
    call :restaurar
    goto end
)

if "%OPCION%"=="6" (
    call :estado
    goto end
)

if "%OPCION%"=="7" (
    call :https
    goto end
)

if "%OPCION%"=="8" (
    call :navegador
    goto end
)

if "%OPCION%"=="0" (
    echo Saliendo...
    exit /b 0
)

echo.
echo [ERROR] Opcion no valida
echo.
pause
exit /b 1

REM ============================================================
REM   FUNCIONES
REM ============================================================

:iniciar_rapido
echo.
echo [INFO] Iniciando aplicacion...
echo.
timeout /t 1 /nobreak
start https://localhost:7120
echo.
echo Ejecutando: dotnet run --launch-profile https
echo.
dotnet run --launch-profile https
exit /b %errorlevel%

:setup_completo
echo.
echo [INFO] SETUP COMPLETO
echo.

echo Paso 1/6: Verificando certificado HTTPS...
dotnet dev-certs https --check >nul 2>&1
if %errorlevel% neq 0 (
    echo [!] Generando certificado...
    dotnet dev-certs https
    if %errorlevel% neq 0 (
        echo [ADVERTENCIA] No se pudo generar automaticamente
        echo Ejecuta como ADMINISTRADOR o intenta: dotnet dev-certs https --trust
        timeout /t 2 /nobreak
    )
) else (
    echo [OK] Certificado valido
)

echo.
echo Paso 2/6: Restaurando dependencias...
dotnet restore
if %errorlevel% neq 0 (
    echo [ERROR] Fallo al restaurar
    pause
    exit /b 1
)
echo [OK] Dependencias restauradas

echo.
echo Paso 3/6: Limpiando archivos temporales...
dotnet clean >nul 2>&1
echo [OK] Limpieza completa

echo.
echo Paso 4/6: Compilando proyecto...
dotnet build
if %errorlevel% neq 0 (
    echo [ERROR] Fallo al compilar
    pause
    exit /b 1
)
echo [OK] Compilacion exitosa

echo.
echo Paso 5/6: Aplicando migraciones de BD...
dotnet ef database update
if %errorlevel% neq 0 (
    echo [ADVERTENCIA] Fallo en migraciones
    timeout /t 1 /nobreak
)
echo [OK] Base de datos actualizada

echo.
echo Paso 6/6: Iniciando aplicacion...
echo.
echo ============================================================
echo   SAGF esta listo
echo   URL: https://localhost:7120
echo   URL alternativa: http://localhost:5289
echo ============================================================
echo.
timeout /t 2 /nobreak
start https://localhost:7120
dotnet run --launch-profile https
exit /b %errorlevel%

:compilar
echo.
echo [INFO] Compilando...
dotnet build
exit /b %errorlevel%

:limpiar
echo.
echo [INFO] Limpiando archivos temporales...
dotnet clean
echo [OK] Limpieza completa
pause
exit /b 0

:restaurar
echo.
echo [INFO] Restaurando dependencias...
dotnet restore
echo [OK] Restauracion completa
pause
exit /b 0

:estado
echo.
echo ============================================================
echo   Estado del Sistema
echo ============================================================
echo.
echo [1] Version de .NET:
dotnet --version
echo.

echo [2] Certificado HTTPS:
dotnet dev-certs https --check
if %errorlevel% equ 0 (
    echo [OK] Certificado valido
) else (
    echo [!] Certificado no valido
)
echo.

echo [3] Proyecto:
if exist "BlazorApp1_Gtos.csproj" (
    echo [OK] BlazorApp1_Gtos.csproj encontrado
) else (
    echo [ERROR] Proyecto no encontrado
)
echo.

echo [4] Base de datos (PostgreSQL):
if exist "appsettings.Development.json" (
    echo [OK] Connection string en appsettings.Development.json
) else (
    echo [!] Sin appsettings.Development.json: se usara PostgreSQL local en localhost:5432
)
echo.

echo [5] Directorio actual:
echo %CD%
echo.

echo ============================================================
pause
exit /b 0

:https
echo.
echo [INFO] Configurando certificado HTTPS
echo.
echo Verificando si se ejecuta como ADMINISTRADOR...
openfiles >nul 2>&1
if errorlevel 1 (
    echo.
    echo [ADVERTENCIA] Se recomienda ejecutar como ADMINISTRADOR
    echo.
)

echo Generando certificado...
dotnet dev-certs https

echo.
echo Confiando en el certificado...
dotnet dev-certs https --trust

if %errorlevel% equ 0 (
    echo [OK] Certificado configurado exitosamente
) else (
    echo [ERROR] Fallo al configurar
)
echo.
pause
exit /b 0

:navegador
echo.
echo [INFO] Abriendo navegador...
start https://localhost:7120
echo Navegador abierto en https://localhost:7120
echo.
pause
exit /b 0

:end
echo.
echo ============================================================
echo Presiona cualquier tecla para salir...
echo ============================================================
pause > nul
