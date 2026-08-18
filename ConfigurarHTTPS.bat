@echo off
REM Script para generar y confiar en el certificado HTTPS de desarrollo
REM Portable: Funciona desde cualquier ubicacion
REM Debe ejecutarse como Administrador

color 0A
title Configurar Certificado HTTPS ^(PORTABLE^)

echo.
echo ============================================================
echo   Configuracion de Certificado HTTPS para Desarrollo
echo ============================================================
echo.

REM Verificar si se ejecuta como Administrador
openfiles >nul 2>&1
if errorlevel 1 (
    echo.
    echo  [ERROR] Este script debe ejecutarse como ADMINISTRADOR
    echo.
    echo  Pasos para ejecutar como Administrador:
    echo  1. Click derecho en este archivo
    echo  2. Selecciona "Ejecutar como administrador"
    echo.
    pause
    exit /b 1
)

echo  Verificando certificado HTTPS de desarrollo...
dotnet dev-certs https --check
if %errorlevel% equ 0 (
    echo.
    echo  [OK] Certificado valido ya existe.
    echo.
    pause
    exit /b 0
)

echo.
echo  Generando certificado HTTPS de desarrollo...
dotnet dev-certs https

echo.
echo  Confiando en el certificado (agregando a la tienda de certificados de confianza)...
dotnet dev-certs https --trust

if %errorlevel% equ 0 (
    echo.
    echo  [OK] Certificado generado y confiado exitosamente.
    echo.
) else (
    echo.
    echo  [ERROR] Fallo al confiar en el certificado.
    echo.
)

pause
