using BlazorApp1_Gtos.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1_Gtos.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Concepto> Conceptos => Set<Concepto>();
    public DbSet<PresupuestoMensual> PresupuestosMensuales => Set<PresupuestoMensual>();
    public DbSet<PresupuestoMensualDetalle> PresupuestosMensualesDetalle => Set<PresupuestoMensualDetalle>();
    public DbSet<Gasto> Gastos => Set<Gasto>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Concepto>(e =>
        {
            e.HasIndex(c => c.Nombre).IsUnique();
        });

        builder.Entity<PresupuestoMensual>(e =>
        {
            e.HasIndex(p => new { p.Anio, p.Mes }).IsUnique();
        });

        builder.Entity<PresupuestoMensualDetalle>(e =>
        {
            e.HasIndex(d => new { d.PresupuestoMensualId, d.ConceptoId }).IsUnique();
            e.Property(d => d.ImportePresupuestado).HasColumnType("decimal(18,2)");
        });

        builder.Entity<Gasto>(e =>
        {
            e.HasIndex(g => g.PresupuestoMensualId);
            e.HasIndex(g => g.UsuarioId);
            e.HasIndex(g => g.ConceptoId);
            e.HasIndex(g => g.Fecha);
            e.Property(g => g.Importe).HasColumnType("decimal(18,2)");
        });
    }
}
