namespace LaCeleste.Application.Auth.Dtos;

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiraUtc,
    Guid ClienteId,
    string Nombre,
    string Apellido,
    string Email,
    int SaldoPuntos,
    string Rol);