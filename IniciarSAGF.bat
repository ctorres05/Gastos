@echo off
title SAGF - Sistema de Administracion de Gastos Familiares
color 0A

echo.
echo ============================================================
echo   SAGF - Sistema de Administracion de Gastos Familiares
echo ============================================================
echo.
echo  Iniciando la aplicacion Blazor...
echo.

cd /d "D:\Programas\GastosCT\BlazorApp1_Gtos\BlazorApp1_Gtos"

echo  Aplicando migraciones de base de datos...
dotnet ef database update
if %errorlevel% neq 0 (
    echo.
    echo  [ERROR] Fallo al aplicar migraciones.
    pause
    exit /b 1
)

echo.
echo  Migraciones aplicadas correctamente.
echo.
echo  Abriendo navegador en https://localhost:7120 ...
start https://localhost:7120

echo.
echo  Compilando y ejecutando la aplicacion...
echo  URL: https://localhost:7120
echo.
echo  Presionar CTRL+C para detener la aplicacion.
echo.

dotnet run --launch-profile https

pause
