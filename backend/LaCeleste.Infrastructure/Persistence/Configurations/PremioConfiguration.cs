using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaCeleste.Infrastructure.Persistence.Configurations;

public sealed class PremioConfiguration : IEntityTypeConfiguration<Premio>
{
    public void Configure(EntityTypeBuilder<Premio> builder)
    {
        builder.ToTable("Premios", table =>
        {
            table.HasCheckConstraint("CK_Premios_CostoPuntos", "[CostoPuntos] > 0");
            table.HasCheckConstraint("CK_Premios_Stock", "[Stock] >= 0");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(p => p.Descripcion).HasMaxLength(500).IsRequired();
        builder.Property(p => p.CostoPuntos).IsRequired();
        builder.Property(p => p.Stock).IsRequired();
        builder.Property(p => p.Activo).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion();
    }
}