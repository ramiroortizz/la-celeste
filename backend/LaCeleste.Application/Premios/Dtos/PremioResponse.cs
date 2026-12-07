namespace LaCeleste.Application.Premios.Dtos;

public sealed record PremioResponse(
    Guid Id,
    string Nombre,
    string Descripcion,
    int CostoPuntos,
    int Stock,
    bool Activo);