using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LaCeleste.Infrastructure.Persistence.Repositories;

public sealed class EfPremioRepository : IPremioRepository
{
    private readonly LaCelesteDbContext _dbContext;

    public EfPremioRepository(LaCelesteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Premio?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Premios.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Premio>> ListarActivosAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Premios
            .AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.CostoPuntos)
            .ThenBy(p => p.Nombre)
            .ToListAsync(cancellationToken);

    public void Agregar(Premio premio) => _dbContext.Premios.Add(premio);
}