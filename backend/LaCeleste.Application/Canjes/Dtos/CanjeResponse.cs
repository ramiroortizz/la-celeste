namespace LaCeleste.Application.Canjes.Dtos;

public sealed record CanjeResponse(
    Guid Id,
    string Cliente,
    string Premio,
    int PuntosUtilizados,
    string Estado,
    DateTime FechaCanjeUtc);