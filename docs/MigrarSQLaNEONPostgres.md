# Migración de Datos: SQLite Local → Neon PostgreSQL

**Proyecto:** SAGF — Blazor Server (.NET 9)
**Fecha:** 2026-07-10
**Propósito:** Migración única de datos desde SQLite local (`sagf.db`) a Neon PostgreSQL para el deploy en Cloud Run.

---

## Prerrequisitos

- [ ] Base de datos creada en [Neon](https://neon.tech) con plan gratuito
- [ ] Connection string de PostgreSQL lista (formato Npgsql)
- [ ] Python 3.14+ instalado (`python --version`)
- [ ] Script de migración: `migrar_a_neon.py`

## Visión General

El entorno local sigue usando SQLite. La migración es **un paso único** para poblar la base de Neon con los datos existentes antes del deploy.

| Entorno | Base de datos | Cuándo se usa |
|---------|---------------|---------------|
| Local (desarrollo) | SQLite (`sagf.db`) | Siempre |
| Producción (Cloud Run) | Neon PostgreSQL | Solo en deploy |

La app detecta automáticamente el motor por la connection string:
- Si contiene `Host=` → PostgreSQL
- Si no → SQLite

---

## Paso 1 — Crear el script de migración

Crear `BlazorApp1_Gtos/migrar_a_neon.py`:

```python
"""
Migración única: SQLite (local) → PostgreSQL (Neon)
Uso: $env:NEON_CS="Host=...;Database=...;Username=...;Password=...;SSL Mode=Require;"
     python migrar_a_neon.py
"""

import sqlite3
import psycopg2
import os
from datetime import datetime

# ─── Configuración ───────────────────────────────────────────────
SQLITE_PATH = r"BlazorApp1_Gtos\sagf.db"
NEON_CS = os.environ.get("NEON_CS", "")

if not NEON_CS:
    print("ERROR: Variable NEON_CS no configurada.")
    print("Ejecutar: $env:NEON_CS=\"Host=...;Database=...;Username=...;Password=...;SSL Mode=Require;\"")
    exit(1)

# ─── Conexiones ──────────────────────────────────────────────────
print("Conectando a SQLite...")
sqlite = sqlite3.connect(SQLITE_PATH)
sqlite.row_factory = sqlite3.Row

print("Conectando a Neon PostgreSQL...")
pg = psycopg2.connect(NEON_CS)
pg.autocommit = False
cur = pg.cursor()

# ─── Orden de migración (respetando FK) ─────────────────────────
TABLAS = [
    "AspNetRoles",
    "AspNetUsers",
    "AspNetRoleClaims",
    "AspNetUserClaims",
    "AspNetUserLogins",
    "AspNetUserRoles",
    "AspNetUserTokens",
    "Rubros",
    "Conceptos",
    "ConceptoRubros",
    "PresupuestosMensuales",
    "PresupuestosMensualesDetalle",
    "Gastos",
    "PresupuestosPersonales",
]

def obtener_columnas_bool(tabla):
    """Obtiene los nombres de columnas booleanas en PostgreSQL."""
    try:
        cur.execute(f"""
            SELECT column_name
            FROM information_schema.columns
            WHERE table_name = '{tabla}'
              AND data_type = 'boolean'
        """)
        return {row[0] for row in cur.fetchall()}
    except Exception:
        return set()

def tipo_a_postgres(valor):
    """Convierte tipos SQLite a PostgreSQL."""
    if valor is None:
        return None
    if isinstance(valor, str):
        # Fechas ISO de SQLite a timestamp
        if len(valor) == 19 and valor[10] == "T":
            return valor.replace("T", " ")
    return valor

def migrar_tabla(tabla):
    """Lee datos de SQLite e inserta en PostgreSQL."""
    # Obtener columnas de SQLite
    cur_sqlite = sqlite.execute(f'SELECT * FROM "{tabla}" LIMIT 0')
    columnas = [desc[0] for desc in cur_sqlite.description]
    placeholders = ", ".join(["%s"] * len(columnas))
    columnas_str = ", ".join([f'"{c}"' for c in columnas])

    # Detectar columnas booleanas en PostgreSQL
    cols_bool = obtener_columnas_bool(tabla)

    # Leer filas de SQLite
    filas = sqlite.execute(f'SELECT * FROM "{tabla}"').fetchall()

    if not filas:
        print(f"  {tabla}: 0 filas (sin datos)")
        return 0

    # Insertar en PostgreSQL
    for fila in filas:
        valores = []
        for c in columnas:
            v = tipo_a_postgres(fila[c])
            if v is not None and c in cols_bool:
                v = bool(v)
            valores.append(v)
        try:
            cur.execute(
                f'INSERT INTO "{tabla}" ({columnas_str}) VALUES ({placeholders})',
                valores,
            )
        except Exception as e:
            print(f"  ERROR en {tabla}: {e}")
            print(f"  Valores: {valores}")
            pg.rollback()
            raise

    pg.commit()
    print(f"  {tabla}: {len(filas)} filas migradas")
    return len(filas)

def actualizar_secuencias():
    """Actualiza las secuencias de PostgreSQL para que arranquen después del ID máximo migrado."""
    tablas_con_serial = [
        "AspNetRoleClaims", "AspNetUserClaims", "AspNetUserLogins", "AspNetUserTokens",
        "Rubros", "Conceptos", "ConceptoRubros",
        "PresupuestosMensuales", "PresupuestosMensualesDetalle",
        "Gastos", "PresupuestosPersonales",
    ]
    for tabla in tablas_con_serial:
        try:
            cur.execute(f'SELECT MAX("Id") FROM "{tabla}"')
            max_id = cur.fetchone()[0]
            if max_id is not None:
                cur.execute(
                    f'SELECT setval(pg_get_serial_sequence(\'"{tabla}"\', \'Id\'), {max_id})'
                )
        except Exception:
            pass
    pg.commit()

# ─── Limpiar datos existentes ────────────────────────────────────
print("\nLimpiando datos existentes en Neon...")
for tabla in reversed(TABLAS):
    try:
        cur.execute(f'TRUNCATE TABLE "{tabla}" CASCADE')
    except Exception:
        pass
pg.commit()

# ─── Ejecución ───────────────────────────────────────────────────
print("Iniciando migración...\n")
print("Las tablas se migran en orden FK-safe (padres antes que hijos).\n")

total = 0
try:
    for tabla in TABLAS:
        try:
            total += migrar_tabla(tabla)
        except Exception as e:
            print(f"  Falló migración de {tabla}: {e}")
            pg.rollback()
            raise
except Exception as e:
    print(f"\nMigración ABORTADA: {e}")
    pg.close()
    sqlite.close()
    exit(1)

# Actualizar secuencias
print("\nActualizando secuencias...")
actualizar_secuencias()

print(f"\nMigracion completada: {total} filas migradas a Neon.")
pg.close()
sqlite.close()
```

---

## Paso 2 — Instalar dependencias Python

```powershell
pip install psycopg2-binary
```

> Si `psycopg2-binary` falla por falta de compilador C, usar `pg8000`:
> ```powershell
> pip install pg8000
> ```
> Y cambiar `import psycopg2` por `import pg8000 as psycopg2` en el script.

---

## Paso 3 — Ejecutar la migración

Desde la **raíz del repositorio** (`BlazorApp1_Gtos/`):

```powershell
$env:NEON_CS="postgresql://usuario:password@ep-xxxx.us-east-2.aws.neon.tech/neondb?sslmode=require&channel_binding=require"

python migrar_a_neon.py
```

> **Nota:** Se puede usar tanto el formato URI (`postgresql://...`) como el formato DSN (`Host=...;Database=...`). psycopg2 acepta ambos.

---

## Paso 4 — Verificar la migración

### Opción A: Desde la app local apuntando a Neon
1. Cambiar temporalmente `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Host=ep-xxxx...;Database=sagfdb;..."
   }
   ```
2. Ejecutar la app localmente (`dotnet run` o `SAGF.bat`)
3. Verificar que aparezcan los datos: rubros, conceptos, gastos, etc.
4. **Volver a dejar** la connection string de SQLite para desarrollo local

### Opción B: Desde Neon Console
1. Ir a [Neon Console](https://console.neon.tech)
2. Seleccionar el proyecto → **Tables**
3. Verificar que cada tabla tenga los registros esperados

### Opción C: Desde cliente SQL (DBeaver, DataGrip, psql)
```powershell
psql "postgresql://usuario:password@ep-xxxx.us-east-1.aws.neon.tech/sagfdb?sslmode=require" -c "SELECT COUNT(*) FROM Gastos;"
```

---

## Rollback (si algo sale mal)

Neon tiene **branching** integrado. Antes de migrar se recomienda:

1. Crear un branch desde el dashboard de Neon:
   - Ir a **Branches** → **Create branch**
   - Nombre: `pre-migracion`
2. Si la migración falla, restaurar el branch `main` desde `pre-migracion`

O alternativamente, eliminar y recrear la base desde Neon Console.

---

## Notas técnicas

| Diferencia | SQLite | PostgreSQL |
|-----------|--------|------------|
| Auto-increment | `INTEGER PRIMARY KEY AUTOINCREMENT` | `SERIAL` / `IDENTITY` |
| Decimal | `REAL` | `NUMERIC(18,2)` |
| Fechas | `TEXT` en ISO 8601 | `TIMESTAMP` |
| Boolean | `INTEGER` (0/1) | `BOOLEAN` |
| FK checks | `PRAGMA foreign_keys = OFF` | `TRUNCATE ... CASCADE` (Neon no permite `session_replication_role`) |

El script maneja estas diferencias automáticamente.

---

## Resumen de pasos

```
1. Crear base en Neon (desde neon.tech)
2. pip install psycopg2-binary
3. $env:NEON_CS="Host=..."
4. python migrar_a_neon.py
5. Verificar datos desde Neon Console o app local apuntando a Neon
6. Deploy a Cloud Run (siguiendo DeployFirebase.md)
```
