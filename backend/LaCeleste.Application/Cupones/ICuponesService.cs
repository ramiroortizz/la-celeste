using LaCeleste.Application.Common;
using LaCeleste.Application.Cupones.Dtos;

namespace LaCeleste.Application.Cupones;

public interface ICuponesService
{
    Task<Result<CuponResponse>> CrearCuponAsync(
        CrearCuponRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<CuponResponse>>> ListarCuponesAsync(
        CancellationToken cancellationToken = default);

    Task<Result<AsignarCuponResponse>> AsignarAsync(
        Guid cuponId,
        AsignarCuponRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<MiCuponResponse>>> ListarMisCuponesAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);

    Task<Result<MiCuponResponse>> UsarAsync(
        Guid clienteId,
        Guid clienteCuponId,
        CancellationToken cancellationToken = default);
}