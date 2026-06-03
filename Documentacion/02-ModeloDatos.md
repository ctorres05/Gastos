# Modelo de Datos — SAGF

## Diagrama Conceptual de Entidades

```
[Usuario] ──< [Gasto]
   |
   └── pertenece al grupo familiar compartido

[Concepto] ──< [PresupuestoMensualDetalle] >── [PresupuestoMensual]
[Concepto] ──< [Gasto] >── [PresupuestoMensual]
```

---

## Entidades

---

### Usuario
Representa a cada miembro del grupo familiar registrado en el sistema.

| Campo          | Tipo         | Restricciones                  |
|----------------|--------------|-------------------------------|
| Id             | Guid         | PK                            |
| Email          | string(200)  | Unico, requerido              |
| NombreCompleto | string(200)  | Requerido                     |
| GoogleId       | string(200)  | Nullable (si usa Google OAuth)|
| EsAdmin        | bool         | Default: false                |
| Activo         | bool         | Default: true                 |
| FechaAlta      | DateTime     | Requerido                     |

---

### Concepto
Catalogo global de conceptos de ingreso o egreso compartido por todos los usuarios.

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

### Gasto
Registro de un gasto o ingreso real cargado por un usuario.

| Campo                | Tipo         | Restricciones                          |
|----------------------|--------------|----------------------------------------|
| Id                   | int          | PK Identity                            |
| PresupuestoMensualId | int          | FK -> PresupuestoMensual (segun fecha) |
| ConceptoId           | int          | FK -> Concepto                         |
| UsuarioId            | Guid         | FK -> Usuario                          |
| Importe              | decimal      | Requerido, mayor que cero              |
| Fecha                | DateTime     | Requerido (puede ser fecha pasada)     |
| Descripcion          | string(500)  | Nullable                               |
| FechaCarga           | DateTime     | Timestamp de cuando se registro        |

Nota: PresupuestoMensualId se determina automaticamente a partir de Anio/Mes de la Fecha del gasto.

---

## Clases C# — Entity Framework Core

```csharp
public enum TipoConcepto { Ingreso, Egreso }

public class Usuario
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? GoogleId { get; set; }
    public bool EsAdmin { get; set; } = false;
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; }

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
    public Guid UsuarioId { get; set; }
    public decimal Importe { get; set; }
    public DateTime Fecha { get; set; }
    public string? Descripcion { get; set; }
    public DateTime FechaCarga { get; set; }

    public PresupuestoMensual PresupuestoMensual { get; set; } = null!;
    public Concepto Concepto { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}
```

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

---

## Estado del Documento

| Version | Fecha      | Estado           |
|---------|------------|------------------|
| 1.0     | 2025-07-14 | Borrador inicial  |
