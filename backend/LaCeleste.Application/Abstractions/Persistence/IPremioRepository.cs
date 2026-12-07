using LaCeleste.Domain.Entities;

namespace LaCeleste.Application.Abstractions.Persistence;

public interface IPremioRepository
{
    Task<Premio?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Premio>> ListarActivosAsync(CancellationToken cancellationToken = default);

    void Agregar(Premio premio);
}