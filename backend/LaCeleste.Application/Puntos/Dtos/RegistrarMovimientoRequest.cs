namespace LaCeleste.Application.Puntos.Dtos;

public sealed record RegistrarMovimientoRequest(
    Guid ClienteId,
    int Cantidad,
    string Descripcion,
    string? ReferenciaOperacion);