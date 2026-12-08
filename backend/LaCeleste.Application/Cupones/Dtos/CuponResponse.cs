namespace LaCeleste.Application.Cupones.Dtos;

public sealed record CuponResponse(
    Guid Id,
    string Nombre,
    string Descripcion,
    string Codigo,
    DateTime FechaInicioUtc,
    DateTime FechaVencimientoUtc,
    bool Activo);