using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Common;
using LaCeleste.Domain.Entities;
using Microsoft.Data.SqlClient;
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

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictoConcurrenciaException();
        }
        catch (DbUpdateException exception) when (EsViolacionDeUnicidad(exception))
        {
            throw new RegistroDuplicadoException();
        }
    }

    public void DescartarCambios() => _dbContext.ChangeTracker.Clear();

    private static bool EsViolacionDeUnicidad(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}