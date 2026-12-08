using LaCeleste.Domain.Enums;

namespace LaCeleste.Application.Canjes.Dtos;

public sealed record CanjeDetalle(
    Guid Id,
    string ClienteNombre,
    string PremioNombre,
    int PuntosUtilizados,
    DateTime FechaCanjeUtc,
    EstadoCanje Estado);