@echo off
REM Script rapido para compilar y ejecutar BlazorApp1_Gtos
REM PORTABLE: Funciona desde cualquier ubicacion

setlocal enabledelayedexpansion

REM Obtener el directorio del script
set "SCRIPT_DIR=%~dp0"
set "PROJECT_DIR=%SCRIPT_DIR%BlazorApp1_Gtos"

if not exist "%PROJECT_DIR%" (
    echo ERROR: Directorio no encontrado: "%PROJECT_DIR%"
    exit /b 1
)

cd /d "%PROJECT_DIR%"

if "%1"=="" (
    echo Compilando y ejecutando BlazorApp1_Gtos...
    dotnet run
) else if "%1"=="build" (
    echo Compilando...
    dotnet build
) else if "%1"=="clean" (
    echo Limpiando...
    dotnet clean
) else if "%1"=="restore" (
    echo Restaurando dependencias...
    dotnet restore
) else if "%1"=="migrate" (
    echo Ejecutando migraciones...
    dotnet ef database update
) else (
    echo Uso: BlazorApp1_Gtos.bat [comando]
    echo.
    echo Comandos disponibles:
    echo   (sin argumentos) - Compilar y ejecutar
    echo   build            - Solo compilar
    echo   clean            - Limpiar archivos generados
    echo   restore          - Restaurar dependencias
    echo   migrate          - Ejecutar migraciones
)
