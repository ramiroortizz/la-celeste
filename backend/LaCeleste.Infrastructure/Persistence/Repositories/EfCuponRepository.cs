using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Cupones.Dtos;
using LaCeleste.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LaCeleste.Infrastructure.Persistence.Repositories;

public sealed class EfCuponRepository : ICuponRepository
{
    private readonly LaCelesteDbContext _dbContext;

    public EfCuponRepository(LaCelesteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Cupon?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Cupones.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Cupon>> ListarAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Cupones
            .AsNoTracking()
            .OrderByDescending(c => c.FechaInicioUtc)
            .ToListAsync(cancellationToken);

    public Task<ClienteCupon?> ObtenerAsignacionAsync(
        Guid clienteId,
        Guid cuponId,
        CancellationToken cancellationToken = default) =>
        _dbContext.ClienteCupones
            .AsNoTracking()
            .FirstOrDefaultAsync(
                cc => cc.ClienteId == clienteId && cc.CuponId == cuponId,
                cancellationToken);

    public Task<ClienteCupon?> ObtenerAsignacionDeClienteAsync(
        Guid asignacionId,
        Guid clienteId,
        CancellationToken cancellationToken = default) =>
        _dbContext.ClienteCupones
            .FirstOrDefaultAsync(
                cc => cc.Id == asignacionId && cc.ClienteId == clienteId,
                cancellationToken);

    public async Task<IReadOnlyList<CuponAsignadoDetalle>> ListarAsignadosAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default) =>
        await (from cc in _dbContext.ClienteCupones.AsNoTracking()
               join c in _dbContext.Cupones.AsNoTracking() on cc.CuponId equals c.Id
               where cc.ClienteId == clienteId
               orderby cc.FechaAsignacionUtc descending
               select new CuponAsignadoDetalle(
                   cc.Id,
                   cc.CuponId,
                   c.Nombre,
                   c.Descripcion,
                   c.Codigo,
                   cc.FechaAsignacionUtc,
                   c.FechaVencimientoUtc,
                   c.Activo,
                   cc.FechaUsoUtc,
                   cc.Estado))
            .ToListAsync(cancellationToken);

    public void AgregarCupon(Cupon cupon) => _dbContext.Cupones.Add(cupon);

    public void AgregarAsignacion(ClienteCupon asignacion) => _dbContext.ClienteCupones.Add(asignacion);
}