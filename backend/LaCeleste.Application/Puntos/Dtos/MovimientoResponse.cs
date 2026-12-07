namespace LaCeleste.Application.Puntos.Dtos;

public sealed record MovimientoResponse(
    Guid Id,
    string Tipo,
    int Cantidad,
    string Descripcion,
    string? ReferenciaOperacion,
    DateTime FechaCreacionUtc);