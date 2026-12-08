using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaCeleste.Infrastructure.Persistence.Configurations;

public sealed class ClienteCuponConfiguration : IEntityTypeConfiguration<ClienteCupon>
{
    public void Configure(EntityTypeBuilder<ClienteCupon> builder)
    {
        builder.ToTable("ClienteCupones");
        builder.HasKey(cc => cc.Id);

        builder.Property(cc => cc.FechaAsignacionUtc).IsRequired();
        builder.Property(cc => cc.Estado).IsRequired();
        builder.Property(cc => cc.RowVersion).IsRowVersion();

        builder.HasOne<Cliente>()
            .WithMany()
            .HasForeignKey(cc => cc.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Cupon>()
            .WithMany()
            .HasForeignKey(cc => cc.CuponId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(cc => new { cc.ClienteId, cc.CuponId }).IsUnique();
        builder.HasIndex(cc => new { cc.ClienteId, cc.Estado });
    }
}