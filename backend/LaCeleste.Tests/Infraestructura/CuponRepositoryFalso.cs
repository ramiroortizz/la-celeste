using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Cupones.Dtos;
using LaCeleste.Domain.Entities;

namespace LaCeleste.Tests.Infraestructura;

internal sealed class CuponRepositoryFalso : ICuponRepository
{
    private readonly PersistenciaEnMemoria _persistencia;

    public CuponRepositoryFalso(PersistenciaEnMemoria persistencia) => _persistencia = persistencia;

    public Task<Cupon?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_persistencia.TryObtenerCupon(id, out var almacenado))
        {
            return Task.FromResult<Cupon?>(null);
        }

        var cupon = ClonadorDeEntidades.Clonar(almacenado!);
        _persistencia.Rastrear(() => _persistencia.GuardarCupon(cupon));
        return Task.FromResult<Cupon?>(cupon);
    }

    public Task<IReadOnlyList<Cupon>> ListarAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Cupon>>(
            _persistencia.Cupones
                .OrderByDescending(c => c.FechaInicioUtc)
                .Select(ClonadorDeEntidades.Clonar)
                .ToList());

    public Task<ClienteCupon?> ObtenerAsignacionAsync(
        Guid clienteId,
        Guid cuponId,
        CancellationToken cancellationToken = default)
    {
        var almacenada = _persistencia.Asignaciones.FirstOrDefault(
            a => a.ClienteId == clienteId && a.CuponId == cuponId);

        return Task.FromResult(almacenada is null ? null : ClonadorDeEntidades.Clonar(almacenada));
    }

    public Task<ClienteCupon?> ObtenerAsignacionDeClienteAsync(
        Guid asignacionId,
        Guid clienteId,
        CancellationToken cancellationToken = default)
    {
        if (!_persistencia.TryObtenerAsignacion(asignacionId, out var almacenada) ||
            almacenada!.ClienteId != clienteId)
        {
            return Task.FromResult<ClienteCupon?>(null);
        }

        var asignacion = ClonadorDeEntidades.Clonar(almacenada);
        _persistencia.Rastrear(() => _persistencia.GuardarAsignacion(asignacion));
        return Task.FromResult<ClienteCupon?>(asignacion);
    }

    public Task<IReadOnlyList<CuponAsignadoDetalle>> ListarAsignadosAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default)
    {
        var detalles = from asignacion in _persistencia.Asignaciones
                       join cupon in _persistencia.Cupones on asignacion.CuponId equals cupon.Id
                       where asignacion.ClienteId == clienteId
                       orderby asignacion.FechaAsignacionUtc descending
                       select new CuponAsignadoDetalle(
                           asignacion.Id,
                           asignacion.CuponId,
                           cupon.Nombre,
                           cupon.Descripcion,
                           cupon.Codigo,
                           asignacion.FechaAsignacionUtc,
                           cupon.FechaVencimientoUtc,
                           cupon.Activo,
                           asignacion.FechaUsoUtc,
                           asignacion.Estado);

        return Task.FromResult<IReadOnlyList<CuponAsignadoDetalle>>(detalles.ToList());
    }

    public void AgregarCupon(Cupon cupon) =>
        _persistencia.ProgramarAlta(() => _persistencia.GuardarCupon(cupon));

    public void AgregarAsignacion(ClienteCupon asignacion) =>
        _persistencia.ProgramarAlta(() => _persistencia.GuardarAsignacion(asignacion));
}
