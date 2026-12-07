using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LaCeleste.Infrastructure.Persistence.Repositories;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly LaCelesteDbContext _dbContext;

    public EfUnitOfWork(LaCelesteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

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