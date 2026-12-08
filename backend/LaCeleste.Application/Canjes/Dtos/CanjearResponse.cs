namespace LaCeleste.Application.Canjes.Dtos;

public sealed record CanjearResponse(
    Guid Id,
    Guid PremioId,
    string Premio,
    int PuntosUtilizados,
    int SaldoPuntos,
    string Estado,
    DateTime FechaCanjeUtc,
    bool Repetido);