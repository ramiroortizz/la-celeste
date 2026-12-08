namespace LaCeleste.Application.Cupones.Dtos;

public sealed record AsignarCuponResponse(
    Guid Id,
    Guid ClienteId,
    Guid CuponId,
    string Estado,
    DateTime FechaAsignacionUtc);