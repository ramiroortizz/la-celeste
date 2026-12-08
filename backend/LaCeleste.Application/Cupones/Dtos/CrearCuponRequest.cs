namespace LaCeleste.Application.Cupones.Dtos;

public sealed record CrearCuponRequest(
    string Nombre,
    string Descripcion,
    string Codigo,
    DateTime FechaInicioUtc,
    DateTime FechaVencimientoUtc);