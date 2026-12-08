using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Canjes.Dtos;
using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LaCeleste.Infrastructure.Persistence.Repositories;

public sealed class EfCanjeRepository : ICanjeRepository
{
    private readonly LaCelesteDbContext _dbContext;

    public EfCanjeRepository(LaCelesteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Canje?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Canjes.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Canje?> ObtenerPorIdempotenciaAsync(
        Guid clienteId,
        string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        _dbContext.Canjes
            .AsNoTracking()
            .FirstOrDefaultAsync(
                c => c.ClienteId == clienteId && c.IdempotencyKey == idempotencyKey,
                cancellationToken);

    public async Task<IReadOnlyList<CanjeDetalle>> ListarPorClienteAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default) =>
        await (from c in _dbContext.Canjes.AsNoTracking()
               join p in _dbContext.Premios.AsNoTracking() on c.PremioId equals p.Id
               join cl in _dbContext.Clientes.AsNoTracking() on c.ClienteId equals cl.Id
               where c.ClienteId == clienteId
               orderby c.FechaCanjeUtc descending
               select new CanjeDetalle(
                   c.Id,
                   cl.Nombre + " " + cl.Apellido,
                   p.Nombre,
                   c.PuntosUtilizados,
                   c.FechaCanjeUtc,
                   c.Estado))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CanjeDetalle>> ListarPendientesAsync(
        CancellationToken cancellationToken = default) =>
        await (from c in _dbContext.Canjes.AsNoTracking()
               join p in _dbContext.Premios.AsNoTracking() on c.PremioId equals p.Id
               join cl in _dbContext.Clientes.AsNoTracking() on c.ClienteId equals cl.Id
               where c.Estado == EstadoCanje.Pendiente
               orderby c.FechaCanjeUtc ascending
               select new CanjeDetalle(
                   c.Id,
                   cl.Nombre + " " + cl.Apellido,
                   p.Nombre,
                   c.PuntosUtilizados,
                   c.FechaCanjeUtc,
                   c.Estado))
            .ToListAsync(cancellationToken);

    public Task<CanjeDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default) =>
        (from c in _dbContext.Canjes.AsNoTracking()
         join p in _dbContext.Premios.AsNoTracking() on c.PremioId equals p.Id
         join cl in _dbContext.Clientes.AsNoTracking() on c.ClienteId equals cl.Id
         where c.Id == id
         select new CanjeDetalle(
             c.Id,
             cl.Nombre + " " + cl.Apellido,
             p.Nombre,
             c.PuntosUtilizados,
             c.FechaCanjeUtc,
             c.Estado))
        .FirstOrDefaultAsync(cancellationToken);

    public void Agregar(Canje canje) => _dbContext.Canjes.Add(canje);
}