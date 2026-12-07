using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LaCeleste.Infrastructure.Persistence.Repositories;

public sealed class EfMovimientoPuntosRepository : IMovimientoPuntosRepository
{
    private readonly LaCelesteDbContext _dbContext;

    public EfMovimientoPuntosRepository(LaCelesteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Agregar(MovimientoPuntos movimiento) => _dbContext.MovimientosPuntos.Add(movimiento);

    public Task<bool> ExisteReferenciaAsync(string referenciaOperacion, CancellationToken cancellationToken = default) =>
        _dbContext.MovimientosPuntos.AnyAsync(m => m.ReferenciaOperacion == referenciaOperacion, cancellationToken);

    public Task<int> ContarAsync(Guid clienteId, CancellationToken cancellationToken = default) =>
        _dbContext.MovimientosPuntos.CountAsync(m => m.ClienteId == clienteId, cancellationToken);

    public async Task<IReadOnlyList<MovimientoPuntos>> ListarAsync(
        Guid clienteId,
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.MovimientosPuntos
            .AsNoTracking()
            .Where(m => m.ClienteId == clienteId)
            .OrderByDescending(m => m.FechaCreacionUtc)
            .ThenByDescending(m => m.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
}