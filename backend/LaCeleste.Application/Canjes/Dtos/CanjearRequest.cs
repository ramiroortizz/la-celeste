namespace LaCeleste.Application.Canjes.Dtos;

public sealed record CanjearRequest(Guid PremioId, string IdempotencyKey);