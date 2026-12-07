using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LaCeleste.Infrastructure.Persistence.Repositories;

public sealed class EfClienteRepository : IClienteRepository
{
    private readonly LaCelesteDbContext _dbContext;

    public EfClienteRepository(LaCelesteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Cliente?> ObtenerPorEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _dbContext.Clientes.FirstOrDefaultAsync(c => c.Email == email, cancellationToken);

    public Task<Cliente?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Clientes.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExisteEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _dbContext.Clientes.AnyAsync(c => c.Email == email, cancellationToken);

    public void Agregar(Cliente cliente) => _dbContext.Clientes.Add(cliente);

    public Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}