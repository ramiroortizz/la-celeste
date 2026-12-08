using LaCeleste.Domain.Enums;

namespace LaCeleste.Application.Cupones.Dtos;

public sealed record CuponAsignadoDetalle(
    Guid Id,
    Guid CuponId,
    string Nombre,
    string Descripcion,
    string Codigo,
    DateTime FechaAsignacionUtc,
    DateTime FechaVencimientoUtc,
    bool CuponActivo,
    DateTime? FechaUsoUtc,
    EstadoCuponCliente Estado);