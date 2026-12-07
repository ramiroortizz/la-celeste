using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaCeleste.Infrastructure.Persistence.Configurations;

public sealed class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("Clientes", table =>
            table.HasCheckConstraint("CK_Clientes_SaldoPuntos", "[SaldoPuntos] >= 0"));

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Apellido).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(320).IsRequired();
        builder.Property(c => c.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(c => c.FechaRegistroUtc).IsRequired();
        builder.Property(c => c.Activo).IsRequired();
        builder.Property(c => c.SaldoPuntos).IsRequired().HasDefaultValue(0);
        builder.Property(c => c.Rol).IsRequired().HasDefaultValue(RolCliente.Cliente);
        builder.Property(c => c.RowVersion).IsRowVersion();

        builder.HasIndex(c => c.Email).IsUnique();
    }
}