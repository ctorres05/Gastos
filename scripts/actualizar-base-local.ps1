# Reemplaza la base local de desarrollo (contenedor Docker "sagf-postgres", base "sagf")
# por una copia de Neon (producción). En Neon solo se lee: el script no modifica nada allá.
#
# Uso (desde la raíz del repo, con Docker Desktop abierto):
#   powershell -ExecutionPolicy Bypass -File scripts\actualizar-base-local.ps1
#
# La dirección de Neon se toma de la variable de entorno de usuario SAGF_NEON_URL, con formato
#   postgresql://usuario:password@host/neondb?sslmode=require
# Si no existe, el script la pide y la guarda (queda solo en esta compu, nunca en el repo).

$ErrorActionPreference = 'Stop'
$contenedor = 'sagf-postgres'

$neon = $env:SAGF_NEON_URL
if ([string]::IsNullOrWhiteSpace($neon)) {
    $neon = [Environment]::GetEnvironmentVariable('SAGF_NEON_URL', 'User')
}
if ([string]::IsNullOrWhiteSpace($neon)) {
    $neon = Read-Host 'Pegá la dirección de Neon (postgresql://...)'
    [Environment]::SetEnvironmentVariable('SAGF_NEON_URL', $neon, 'User')
    Write-Host 'Dirección guardada en la variable de usuario SAGF_NEON_URL.'
}

docker container inspect $contenedor *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Creando el contenedor $contenedor (PostgreSQL 17, puerto 5432)..."
    docker run -d --name $contenedor --restart unless-stopped -p 5432:5432 `
        -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=sagf postgres:17 | Out-Null
    Start-Sleep -Seconds 5
}
docker start $contenedor | Out-Null

# Todo corre dentro del contenedor, que ya trae pg_dump y pg_restore.
# Primero se descarga la copia completa: si falla, la base local queda como estaba.
# La tabla DataProtectionKeys no se copia: son las claves de sesión de producción
# y la app crea la suya al arrancar.
$script = @'
set -e
echo "Descargando copia de Neon..."
pg_dump "$NEON_URL" --format=custom --no-owner --no-acl --exclude-table='"DataProtectionKeys"' -f /tmp/neon.dump
echo "Reemplazando la base local 'sagf'..."
dropdb -U postgres --force --if-exists sagf
createdb -U postgres sagf
pg_restore -U postgres --no-owner --no-acl -d sagf /tmp/neon.dump
rm /tmp/neon.dump
echo "Gastos copiados: $(psql -U postgres -d sagf -Atc 'select count(*) from "Gastos"')"
'@ -replace "`r", ''

# El script se pasa como archivo (UTF-8 sin BOM): si se manda por la entrada estándar,
# PowerShell 5.1 le antepone un BOM y sh no lo entiende.
$temporal = Join-Path $env:TEMP 'sagf-copia-neon.sh'
[IO.File]::WriteAllText($temporal, $script, (New-Object System.Text.UTF8Encoding $false))
docker cp $temporal "${contenedor}:/tmp/copia-neon.sh" | Out-Null
Remove-Item $temporal

docker exec -e "NEON_URL=$neon" $contenedor sh /tmp/copia-neon.sh
$codigo = $LASTEXITCODE
docker exec $contenedor rm -f /tmp/copia-neon.sh /tmp/neon.dump
if ($codigo -ne 0) { throw "La copia falló (código $codigo)." }
Write-Host 'Listo: la base local tiene una copia actualizada de Neon.'
