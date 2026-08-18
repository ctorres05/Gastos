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

def tipo_a_postgres(valor):
    """Convierte tipos SQLite a PostgreSQL."""
    if valor is None:
        return None
    if isinstance(valor, str):
        # Fechas ISO de SQLite a timestamp
        if len(valor) == 19 and valor[10] == "T":
            return valor.replace("T", " ")
    return valor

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
            pass  # La tabla puede no tener columna Id
    pg.commit()

# ─── Limpiar datos existentes ────────────────────────────────────
print("\nLimpiando datos existentes en Neon...")
for tabla in reversed(TABLAS):
    try:
        cur.execute(f'TRUNCATE TABLE "{tabla}" CASCADE')
    except Exception:
        pass  # La tabla puede no existir aún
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
