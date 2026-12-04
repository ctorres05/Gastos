using BlazorApp1_Gtos.Models;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1_Gtos.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>, IDataProtectionKeyContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Claves de Data Protection (cifran la cookie de sesión). Se guardan en la base para que
    // sobrevivan a los reinicios del contenedor: si no, cada reinicio cierra todas las sesiones.
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Concepto> Conceptos => Set<Concepto>();
    public DbSet<Rubro> Rubros => Set<Rubro>();
    public DbSet<ConceptoRubro> ConceptoRubros => Set<ConceptoRubro>();
    public DbSet<PresupuestoMensual> PresupuestosMensuales => Set<PresupuestoMensual>();
    public DbSet<PresupuestoMensualDetalle> PresupuestosMensualesDetalle => Set<PresupuestoMensualDetalle>();
    public DbSet<Gasto> Gastos => Set<Gasto>();
    public DbSet<PresupuestoPersonal> PresupuestosPersonales => Set<PresupuestoPersonal>();
    public DbSet<SeguimientoGasto> SeguimientosGastos => Set<SeguimientoGasto>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Concepto>(e =>
        {
            e.HasIndex(c => c.Nombre).IsUnique();
        });

        builder.Entity<Rubro>(e =>
        {
            e.HasIndex(r => r.Nombre).IsUnique();
        });

        builder.Entity<ConceptoRubro>(e =>
        {
            e.HasKey(cr => new { cr.ConceptoId, cr.RubroId });
            e.HasIndex(cr => cr.RubroId);

            e.HasOne(cr => cr.Concepto)
                .WithMany(c => c.Rubros)
                .HasForeignKey(cr => cr.ConceptoId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(cr => cr.Rubro)
                .WithMany(r => r.Conceptos)
                .HasForeignKey(cr => cr.RubroId)
                .OnDelete(DeleteBehavior.Cascade);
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
            e.Property(g => g.Id).ValueGeneratedOnAdd();

            // Relación con el usuario sin propiedad de navegación (el modelo vive en el
            // proyecto Shared, que no conoce Identity). El esquema de la base no cambia.
            e.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(g => g.UsuarioId);
        });

        builder.Entity<PresupuestoPersonal>(e =>
        {
            e.HasIndex(p => p.UsuarioId);
            e.HasIndex(p => p.Estado);
            e.HasIndex(p => new { p.Anio, p.Mes });
            e.HasIndex(p => new { p.UsuarioId, p.Nombre, p.Anio, p.Mes }).IsUnique();
            e.Property(p => p.MontoObjetivo).HasColumnType("decimal(18,2)");
            e.Property(p => p.MontoActual).HasColumnType("decimal(18,2)");

            e.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(p => p.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SeguimientoGasto>(e =>
        {
            e.HasIndex(s => s.UsuarioId).IsUnique();
            e.Property(s => s.ConceptosSeleccionados).HasMaxLength(1000);
        });
    }
}
