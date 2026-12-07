namespace LaCeleste.Application.Premios.Dtos;

public sealed record CrearPremioRequest(
    string Nombre,
    string Descripcion,
    int CostoPuntos,
    int Stock);