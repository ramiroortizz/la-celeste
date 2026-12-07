using LaCeleste.Domain.Entities;

namespace LaCeleste.Application.Abstractions.Persistence;

public interface IMovimientoPuntosRepository
{
    void Agregar(MovimientoPuntos movimiento);

    Task<bool> ExisteReferenciaAsync(string referenciaOperacion, CancellationToken cancellationToken = default);

    Task<int> ContarAsync(Guid clienteId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MovimientoPuntos>> ListarAsync(
        Guid clienteId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);
}