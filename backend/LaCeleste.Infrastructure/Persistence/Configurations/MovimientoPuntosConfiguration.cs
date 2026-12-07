using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaCeleste.Infrastructure.Persistence.Configurations;

public sealed class MovimientoPuntosConfiguration : IEntityTypeConfiguration<MovimientoPuntos>
{
    public void Configure(EntityTypeBuilder<MovimientoPuntos> builder)
    {
        builder.ToTable("MovimientosPuntos", table =>
            table.HasCheckConstraint("CK_MovimientosPuntos_Cantidad", "[Cantidad] > 0"));

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Tipo).IsRequired();
        builder.Property(m => m.Cantidad).IsRequired();
        builder.Property(m => m.Descripcion).HasMaxLength(200).IsRequired();
        builder.Property(m => m.ReferenciaOperacion).HasMaxLength(100);
        builder.Property(m => m.FechaCreacionUtc).IsRequired();

        builder.HasOne<Cliente>()
            .WithMany()
            .HasForeignKey(m => m.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.ClienteId, m.FechaCreacionUtc });

        builder.HasIndex(m => m.ReferenciaOperacion)
            .IsUnique()
            .HasFilter("[ReferenciaOperacion] IS NOT NULL");
    }
}