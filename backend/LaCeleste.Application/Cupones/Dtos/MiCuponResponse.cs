namespace LaCeleste.Application.Cupones.Dtos;

public sealed record MiCuponResponse(
    Guid Id,
    string Nombre,
    string Descripcion,
    string Codigo,
    string Estado,
    DateTime FechaAsignacionUtc,
    DateTime FechaVencimientoUtc,
    DateTime? FechaUsoUtc);