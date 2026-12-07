using LaCeleste.Application.Common;
using LaCeleste.Application.Premios.Dtos;

namespace LaCeleste.Application.Premios;

public interface IPremiosService
{
    Task<Result<PremioResponse>> CrearAsync(
        CrearPremioRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<PremioResponse>>> ListarActivosAsync(
        CancellationToken cancellationToken = default);

    Task<Result<PremioResponse>> ReponerStockAsync(
        Guid premioId,
        ReponerStockRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PremioResponse>> CambiarEstadoAsync(
        Guid premioId,
        CambiarEstadoPremioRequest request,
        CancellationToken cancellationToken = default);
}