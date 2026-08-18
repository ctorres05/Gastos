# Modelo de Datos — SAGF

## Diagrama Conceptual de Entidades

```
[ApplicationUser] ──< [Gasto]
   |
   └── hereda de ASP.NET Identity (IdentityUser)

[Concepto] ──< [PresupuestoMensualDetalle] >── [PresupuestoMensual]
[Concepto] ──< [Gasto] >── [PresupuestoMensual]
[Concepto] >──< [Rubro]   (tabla pivote: ConceptoRubro)
```

---

## Entidades

---

### ApplicationUser
Representa a cada miembro del grupo familiar registrado en el sistema. Hereda de `IdentityUser` (ASP.NET Core Identity), por lo que `Id`, `Email`, `UserName` y campos de seguridad son provistos por el framework.

| Campo          | Tipo         | Restricciones                         |
|----------------|--------------|--------------------------------------|
| Id             | string       | PK (heredado de IdentityUser, GUID como string) |
| Email          | string       | Unico, requerido (heredado)           |
| NombreCompleto | string(200)  | Requerido                            |
| GoogleId       | string       | Nullable (si usa Google OAuth)       |
| Activo         | bool         | Default: true                        |
| FechaAlta      | DateTime     | Default: DateTime.UtcNow             |

Nota: El campo `EsAdmin` fue eliminado; el control de roles se maneja mediante ASP.NET Identity Roles.

---

### Concepto
Catalogo global de conceptos de ingreso o egreso compartido por todos los usuarios. Puede asociarse a uno o varios rubros para agrupacion en reportes.

| Campo       | Tipo        | Restricciones                        |
|-------------|-------------|-------------------------------------|
| Id          | int         | PK Identity                         |
| Nombre      | string(150) | Unico, requerido                    |
| Tipo        | enum        | Ingreso / Egreso                    |
| Descripcion | string(500) | Nullable                            |
| Activo      | bool        | Default: true                       |
| FechaAlta   | DateTime    | Requerido                           |

---

### PresupuestoMensual
Cabecera del presupuesto de un mes/anio determinado.

| Campo        | Tipo     | Restricciones                           |
|--------------|----------|-----------------------------------------|
| Id           | int      | PK Identity                             |
| Anio         | int      | Requerido                               |
| Mes          | int      | Requerido (1-12)                        |
| Observacion  | string   | Nullable                                |
| FechaCreacion| DateTime | Requerido                               |

Restriccion: (Anio, Mes) unico.

---

### PresupuestoMensualDetalle
Importe presupuestado por concepto dentro de un presupuesto mensual.

| Campo                | Tipo     | Restricciones                     |
|----------------------|----------|-----------------------------------|
| Id                   | int      | PK Identity                       |
| PresupuestoMensualId | int      | FK -> PresupuestoMensual          |
| ConceptoId           | int      | FK -> Concepto                    |
| ImportePresupuestado | decimal  | Requerido, mayor que cero         |

Restriccion: (PresupuestoMensualId, ConceptoId) unico.

---

### Rubro
Agrupador opcional de conceptos para reportes minimalistas. Un concepto puede pertenecer a varios rubros y un rubro puede contener varios conceptos.

| Campo       | Tipo        | Restricciones                        |
|-------------|-------------|-------------------------------------|
| Id          | int         | PK Identity                         |
| Nombre      | string(150) | Unico, requerido                    |
| Descripcion | string(500) | Nullable                            |
| Activo      | bool        | Default: true                       |
| FechaAlta   | DateTime    | Requerido                           |

---

### ConceptoRubro
Tabla pivote que implementa la relacion muchos-a-muchos entre Concepto y Rubro.

| Campo      | Tipo | Restricciones           |
|------------|------|-------------------------|
| ConceptoId | int  | PK parte, FK -> Concepto |
| RubroId    | int  | PK parte, FK -> Rubro   |

Restriccion: (ConceptoId, RubroId) es la clave primaria compuesta.

---

### Gasto
Registro de un gasto o ingreso real cargado por un usuario.

| Campo                | Tipo         | Restricciones                          |
|----------------------|--------------|----------------------------------------|
| Id                   | int          | PK Identity                            |
| PresupuestoMensualId | int          | FK -> PresupuestoMensual (segun fecha) |
| ConceptoId           | int          | FK -> Concepto                         |
| UsuarioId            | string       | FK -> ApplicationUser (Identity ID)    |
| Importe              | decimal      | Requerido, mayor que cero              |
| Fecha                | DateTime     | Requerido (puede ser fecha pasada)     |
| Descripcion          | string(500)  | Nullable                               |
| FechaCarga           | DateTime     | Timestamp de cuando se registro        |

Nota: PresupuestoMensualId se determina automaticamente a partir de Anio/Mes de la Fecha del gasto.

---

## Clases C# — Entity Framework Core

```csharp
public enum TipoConcepto { Ingreso, Egreso }

// Hereda de IdentityUser (ASP.NET Core Identity)
public class ApplicationUser : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string? GoogleId { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.UtcNow;

    public ICollection<Gasto> Gastos { get; set; } = [];
}

public class Concepto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public TipoConcepto Tipo { get; set; }
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; }

    public ICollection<PresupuestoMensualDetalle> Detalles { get; set; } = [];
    public ICollection<Gasto> Gastos { get; set; } = [];
    public ICollection<ConceptoRubro> Rubros { get; set; } = [];
}

public class PresupuestoMensual
{
    public int Id { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string? Observacion { get; set; }
    public DateTime FechaCreacion { get; set; }

    public ICollection<PresupuestoMensualDetalle> Detalles { get; set; } = [];
    public ICollection<Gasto> Gastos { get; set; } = [];
}

public class PresupuestoMensualDetalle
{
    public int Id { get; set; }
    public int PresupuestoMensualId { get; set; }
    public int ConceptoId { get; set; }
    public decimal ImportePresupuestado { get; set; }

    public PresupuestoMensual PresupuestoMensual { get; set; } = null!;
    public Concepto Concepto { get; set; } = null!;
}

public class Gasto
{
    public int Id { get; set; }
    public int PresupuestoMensualId { get; set; }
    public int ConceptoId { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public decimal Importe { get; set; }
    public DateTime Fecha { get; set; }
    public string? Descripcion { get; set; }
    public DateTime FechaCarga { get; set; } = DateTime.UtcNow;

    public PresupuestoMensual PresupuestoMensual { get; set; } = null!;
    public Concepto Concepto { get; set; } = null!;
    public ApplicationUser Usuario { get; set; } = null!;
}

public class Rubro
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; }

    public ICollection<ConceptoRubro> Conceptos { get; set; } = [];
}

public class ConceptoRubro
{
    public int ConceptoId { get; set; }
    public int RubroId { get; set; }

    public Concepto Concepto { get; set; } = null!;
    public Rubro Rubro { get; set; } = null!;
}
```

---

## DTOs (Data Transfer Objects)

Clases auxiliares usadas en servicios y reportes, no mapeadas a tablas.

### AporteUsuarioDto
Resumen de movimientos de un usuario por tipo (Ingreso/Egreso).

| Campo               | Tipo         |
|---------------------|--------------|
| UsuarioNombre       | string       |
| Tipo                | TipoConcepto |
| Total               | decimal      |
| CantidadMovimientos | int          |

---

### ResumenConceptoDto
Ejecucion presupuestaria por concepto (presupuestado vs real).

| Campo               | Tipo         |
|---------------------|--------------|
| ConceptoNombre      | string       |
| Tipo                | TipoConcepto |
| Presupuestado       | decimal      |
| Gastado             | decimal      |
| Diferencia          | decimal      |
| PorcentajeEjecucion | decimal      |

---

### ResumenRubroDto
Balance presupuestado vs real agrupado por rubro.

| Campo                  | Tipo    | Notas                        |
|------------------------|---------|------------------------------|
| RubroId                | int?    | Nullable (gastos sin rubro)  |
| RubroNombre            | string  |                              |
| IngresosPresupuestados | decimal |                              |
| IngresosReales         | decimal |                              |
| EgresosPresupuestados  | decimal |                              |
| EgresosReales          | decimal |                              |
| BalancePresupuestado   | decimal | Calculado (ingresos-egresos) |
| BalanceReal            | decimal | Calculado (ingresos-egresos) |

---

### ComparativoMesDto
Comparativo mensual de presupuestado vs real para un anio.

| Campo                  | Tipo    | Notas                        |
|------------------------|---------|------------------------------|
| Mes                    | int     |                              |
| NombreMes              | string  |                              |
| IngresosPresupuestados | decimal |                              |
| IngresosReales         | decimal |                              |
| EgresosPresupuestados  | decimal |                              |
| EgresosReales          | decimal |                              |
| BalancePresupuestado   | decimal | Calculado                    |
| BalanceReal            | decimal | Calculado                    |
| TieneDatos             | bool    |                              |

---

### ConceptoAsignacionRubroDto
Usado en la pantalla de asignacion de conceptos a rubros.

| Campo          | Tipo         |
|----------------|--------------|
| ConceptoId     | int          |
| ConceptoNombre | string       |
| Tipo           | TipoConcepto |
| Activo         | bool         |
| Asignado       | bool         |

---

## Indices Recomendados

| Tabla                    | Campos                         | Motivo                              |
|--------------------------|--------------------------------|-------------------------------------|
| PresupuestoMensual       | (Anio, Mes)                    | Busqueda por periodo                |
| PresupuestoMensualDetalle| (PresupuestoMensualId, ConceptoId) | Unicidad y joins de reportes    |
| Gasto                    | (PresupuestoMensualId)         | Filtros por mes en reportes         |
| Gasto                    | (UsuarioId)                    | Reportes por usuario                |
| Gasto                    | (ConceptoId)                   | Reportes por concepto               |
| Gasto                    | (Fecha)                        | Carga con fecha historica           |
| Rubro                    | (Nombre)                       | Unicidad de nombre de rubro         |
| ConceptoRubro            | (ConceptoId, RubroId)          | PK compuesta (tabla pivote)         |
| ConceptoRubro            | (RubroId)                      | Busqueda de conceptos por rubro     |

---

## Estado del Documento

| Version | Fecha      | Estado           |
|---------|------------|------------------|
| 1.0     | 2025-07-14 | Borrador inicial  |
| 1.1     | 2026-06-04 | Incorporacion de Rubro y ConceptoRubro |
| 1.2     | 2026-06-22 | Actualizacion: ApplicationUser (ASP.NET Identity), UsuarioId como string en Gasto, agregados DTOs de reportes |
