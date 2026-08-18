@echo off
REM Script simple para iniciar SAGF
REM Portable: Detecta automaticamente el directorio del proyecto

setlocal enabledelayedexpansion
color 0A
title SAGF - Iniciando...

REM Detectar el directorio del script
set "SCRIPT_DIR=%~dp0"
REM Ir al directorio del proyecto (BlazorApp1_Gtos subcarpeta)
cd /d "%SCRIPT_DIR%BlazorApp1_Gtos"

if not exist "BlazorApp1_Gtos.csproj" (
    echo [ERROR] No se encuentra BlazorApp1_Gtos.csproj
    echo Asegurate de ejecutar desde la carpeta raiz del proyecto
    pause
    exit /b 1
)

echo.
echo ============================================================
echo   SAGF - Sistema de Administracion de Gastos Familiares
echo ============================================================
echo.
echo  Iniciando aplicacion en https://localhost:7120
echo.

REM Abrir navegador en 2 segundos
timeout /t 2 /nobreak
start https://localhost:7120

REM Ejecutar la aplicacion
dotnet run --launch-profile https

pause
