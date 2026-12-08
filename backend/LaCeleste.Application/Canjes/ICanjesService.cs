using LaCeleste.Application.Canjes.Dtos;
using LaCeleste.Application.Common;

namespace LaCeleste.Application.Canjes;

public interface ICanjesService
{
    Task<Result<CanjearResponse>> CanjearAsync(
        Guid clienteId,
        CanjearRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<CanjeResponse>>> ListarPorClienteAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<CanjeResponse>>> ListarPendientesAsync(
        CancellationToken cancellationToken = default);

    Task<Result<CanjeResponse>> MarcarEntregadoAsync(
        Guid canjeId,
        CancellationToken cancellationToken = default);

    Task<Result<CanjeResponse>> CancelarAsync(
        Guid canjeId,
        CancellationToken cancellationToken = default);
}