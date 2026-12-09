using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Canjes.Dtos;
using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;

namespace LaCeleste.Tests.Infraestructura;

internal sealed class CanjeRepositoryFalso : ICanjeRepository
{
    private readonly PersistenciaEnMemoria _persistencia;

    public CanjeRepositoryFalso(PersistenciaEnMemoria persistencia) => _persistencia = persistencia;

    public Task<Canje?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_persistencia.TryObtenerCanje(id, out var almacenado))
        {
            return Task.FromResult<Canje?>(null);
        }

        var canje = ClonadorDeEntidades.Clonar(almacenado!);
        _persistencia.Rastrear(() => _persistencia.GuardarCanje(canje));
        return Task.FromResult<Canje?>(canje);
    }

    public Task<Canje?> ObtenerPorIdempotenciaAsync(
        Guid clienteId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var almacenado = _persistencia.Canjes.FirstOrDefault(
            c => c.ClienteId == clienteId && c.IdempotencyKey == idempotencyKey);

        return Task.FromResult(almacenado is null ? null : ClonadorDeEntidades.Clonar(almacenado));
    }

    public Task<IReadOnlyList<CanjeDetalle>> ListarPorClienteAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CanjeDetalle>>(
            _persistencia.Canjes
                .Where(c => c.ClienteId == clienteId)
                .OrderByDescending(c => c.FechaCanjeUtc)
                .Select(MapearDetalle)
                .OfType<CanjeDetalle>()
                .ToList());

    public Task<IReadOnlyList<CanjeDetalle>> ListarPendientesAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CanjeDetalle>>(
            _persistencia.Canjes
                .Where(c => c.Estado == EstadoCanje.Pendiente)
                .OrderBy(c => c.FechaCanjeUtc)
                .Select(MapearDetalle)
                .OfType<CanjeDetalle>()
                .ToList());

    public Task<CanjeDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_persistencia.TryObtenerCanje(id, out var almacenado) || almacenado is null)
        {
            return Task.FromResult<CanjeDetalle?>(null);
        }

        return Task.FromResult(MapearDetalle(almacenado));
    }

    public void Agregar(Canje canje) =>
        _persistencia.ProgramarAlta(() => _persistencia.GuardarCanje(canje));

    private CanjeDetalle? MapearDetalle(Canje canje)
    {
        if (!_persistencia.TryObtenerCliente(canje.ClienteId, out var cliente) ||
            !_persistencia.TryObtenerPremio(canje.PremioId, out var premio) ||
            cliente is null ||
            premio is null)
        {
            return null;
        }

        return new CanjeDetalle(
            canje.Id,
            $"{cliente.Nombre} {cliente.Apellido}",
            premio.Nombre,
            canje.PuntosUtilizados,
            canje.FechaCanjeUtc,
            canje.Estado);
    }
}
