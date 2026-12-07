using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaCeleste.Infrastructure.Persistence.Configurations;

public sealed class CuponConfiguration : IEntityTypeConfiguration<Cupon>
{
    public void Configure(EntityTypeBuilder<Cupon> builder)
    {
        builder.ToTable("Cupones", table =>
            table.HasCheckConstraint("CK_Cupones_Fechas", "[FechaVencimientoUtc] > [FechaInicioUtc]"));

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Descripcion).HasMaxLength(500).IsRequired();
        builder.Property(c => c.Codigo).HasMaxLength(50).IsRequired();
        builder.Property(c => c.FechaInicioUtc).IsRequired();
        builder.Property(c => c.FechaVencimientoUtc).IsRequired();
        builder.Property(c => c.Activo).IsRequired();

        builder.HasIndex(c => c.Codigo).IsUnique();
    }
}