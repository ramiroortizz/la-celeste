using LaCeleste.Application.Common;
using LaCeleste.Application.Puntos.Dtos;

namespace LaCeleste.Application.Puntos;

public interface IPuntosService
{
    Task<Result<OperacionPuntosResponse>> AcreditarAsync(
        RegistrarMovimientoRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<OperacionPuntosResponse>> DebitarAsync(
        RegistrarMovimientoRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<HistorialResponse>> HistorialAsync(
        Guid clienteId,
        int pagina,
        int tamano,
        CancellationToken cancellationToken = default);
}