using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaCeleste.Infrastructure.Persistence.Configurations;

public sealed class CanjeConfiguration : IEntityTypeConfiguration<Canje>
{
    public void Configure(EntityTypeBuilder<Canje> builder)
    {
        builder.ToTable("Canjes", table =>
            table.HasCheckConstraint("CK_Canjes_PuntosUtilizados", "[PuntosUtilizados] > 0"));

        builder.HasKey(c => c.Id);

        builder.Property(c => c.PuntosUtilizados).IsRequired();
        builder.Property(c => c.FechaCanjeUtc).IsRequired();
        builder.Property(c => c.Estado).IsRequired();
        builder.Property(c => c.IdempotencyKey).HasMaxLength(100).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion();

        builder.HasOne<Cliente>()
            .WithMany()
            .HasForeignKey(c => c.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Premio>()
            .WithMany()
            .HasForeignKey(c => c.PremioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.ClienteId, c.IdempotencyKey }).IsUnique();
        builder.HasIndex(c => new { c.ClienteId, c.FechaCanjeUtc });
        builder.HasIndex(c => new { c.Estado, c.FechaCanjeUtc });
    }
}