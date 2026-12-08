using LaCeleste.Application.Canjes.Dtos;
using LaCeleste.Domain.Entities;

namespace LaCeleste.Application.Abstractions.Persistence;

public interface ICanjeRepository
{
    Task<Canje?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Canje?> ObtenerPorIdempotenciaAsync(
        Guid clienteId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CanjeDetalle>> ListarPorClienteAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CanjeDetalle>> ListarPendientesAsync(
        CancellationToken cancellationToken = default);

    Task<CanjeDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default);

    void Agregar(Canje canje);
}