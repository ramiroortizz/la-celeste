using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using LaCeleste.Infrastructure.Persistence.Converters;
namespace LaCeleste.Infrastructure.Persistence;

public sealed class LaCelesteDbContext : DbContext
{
    public LaCelesteDbContext(DbContextOptions<LaCelesteDbContext> options)
        : base(options)
    {
    }

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<MovimientoPuntos> MovimientosPuntos => Set<MovimientoPuntos>();
    public DbSet<Premio> Premios => Set<Premio>();
    public DbSet<Canje> Canjes => Set<Canje>();
    public DbSet<Cupon> Cupones => Set<Cupon>();
    public DbSet<ClienteCupon> ClienteCupones => Set<ClienteCupon>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LaCelesteDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
    configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }
    
}