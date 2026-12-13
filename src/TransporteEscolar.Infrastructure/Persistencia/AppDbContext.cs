using Microsoft.EntityFrameworkCore;
using TransporteEscolar.Application.Habilitaciones;

namespace TransporteEscolar.Infrastructure.Persistencia;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Habilitacion> Habilitaciones => Set<Habilitacion>();
    public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();
    public DbSet<DocumentoHabilitacion> Documentos => Set<DocumentoHabilitacion>();
    public DbSet<RegistroAuditoria> RegistrosAuditoria => Set<RegistroAuditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Habilitacion>(entity =>
        {
            entity.ToTable("habilitaciones");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Identificador).HasMaxLength(7).IsRequired();
            entity.HasIndex(e => e.Identificador).IsUnique();

            entity.Property(e => e.NumeroExpediente).HasColumnName("numero_expediente").HasMaxLength(12).IsRequired();
            entity.HasIndex(e => e.NumeroExpediente).IsUnique();

            entity.Property(e => e.TipoTramite).HasColumnName("tipo_tramite").HasMaxLength(20).HasDefaultValue("Nueva").IsRequired();

            entity.Property(e => e.CodigoPartido).HasMaxLength(3).IsRequired();
            entity.Property(e => e.NombreTitular).HasMaxLength(200).IsRequired();
            entity.Property(e => e.CuitDni).HasMaxLength(20).IsRequired();

            entity.Property(e => e.TipoTitular).HasConversion<string>().HasMaxLength(30);
            entity.Property(e => e.Alcance).HasConversion<string>().HasMaxLength(30);
            entity.Property(e => e.Estado).HasConversion<string>().HasMaxLength(30);

            entity.Property(e => e.Version).IsConcurrencyToken();

            entity.HasMany(e => e.Vehiculos)
                .WithOne()
                .HasForeignKey(v => v.HabilitacionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Documentos)
                .WithOne()
                .HasForeignKey(d => d.HabilitacionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Vehiculo>(entity =>
        {
            entity.ToTable("vehiculos");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Dominio).HasMaxLength(10).IsRequired();
            entity.HasIndex(e => new { e.HabilitacionId, e.Dominio }).IsUnique();
        });

        modelBuilder.Entity<DocumentoHabilitacion>(entity =>
        {
            entity.ToTable("documentos_habilitacion");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Tipo).HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.NombreArchivo).HasMaxLength(255).IsRequired();
            entity.Property(e => e.RutaAlmacenamiento).HasMaxLength(500).IsRequired();
            entity.Property(e => e.HashSha256).HasMaxLength(64).IsRequired();
        });

        modelBuilder.Entity<RegistroAuditoria>(entity =>
        {
            entity.ToTable("registros_auditoria");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EstadoAnterior).HasConversion<string>().HasMaxLength(30);
            entity.Property(e => e.EstadoNuevo).HasConversion<string>().HasMaxLength(30);
            entity.Property(e => e.Accion).HasConversion<string>().HasMaxLength(30);
            entity.Property(e => e.Usuario).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Observacion).HasMaxLength(1000);
            entity.HasIndex(e => e.HabilitacionId);
        });
    }
}
