using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Domain.Entities;

namespace LaCeleste.Tests.Infraestructura;

internal sealed class MovimientoPuntosRepositoryFalso : IMovimientoPuntosRepository
{
    private readonly PersistenciaEnMemoria _persistencia;

    public MovimientoPuntosRepositoryFalso(PersistenciaEnMemoria persistencia) => _persistencia = persistencia;

    public void Agregar(MovimientoPuntos movimiento) =>
        _persistencia.ProgramarAlta(() => _persistencia.GuardarMovimiento(movimiento));

    public Task<bool> ExisteReferenciaAsync(
        string referenciaOperacion,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_persistencia.Movimientos.Any(m => m.ReferenciaOperacion == referenciaOperacion));

    public Task<int> ContarAsync(Guid clienteId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_persistencia.Movimientos.Count(m => m.ClienteId == clienteId));

    public Task<IReadOnlyList<MovimientoPuntos>> ListarAsync(
        Guid clienteId,
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MovimientoPuntos>>(
            _persistencia.Movimientos
                .Where(m => m.ClienteId == clienteId)
                .OrderByDescending(m => m.FechaCreacionUtc)
                .ThenByDescending(m => m.Id)
                .Skip(skip)
                .Take(take)
                .Select(ClonadorDeEntidades.Clonar)
                .ToList());
}
