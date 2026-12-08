using LaCeleste.Application.Cupones.Dtos;
using LaCeleste.Domain.Entities;

namespace LaCeleste.Application.Abstractions.Persistence;

public interface ICuponRepository
{
    Task<Cupon?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Cupon>> ListarAsync(CancellationToken cancellationToken = default);

    Task<ClienteCupon?> ObtenerAsignacionAsync(
        Guid clienteId,
        Guid cuponId,
        CancellationToken cancellationToken = default);

    Task<ClienteCupon?> ObtenerAsignacionDeClienteAsync(
        Guid asignacionId,
        Guid clienteId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CuponAsignadoDetalle>> ListarAsignadosAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);

    void AgregarCupon(Cupon cupon);

    void AgregarAsignacion(ClienteCupon asignacion);
}