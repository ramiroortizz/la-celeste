namespace LaCeleste.Application.Perfil.Dtos;

public sealed record PerfilResponse(
    Guid Id,
    string Nombre,
    string Apellido,
    string Email,
    int SaldoPuntos,
    string Rol,
    bool Activo,
    DateTime FechaRegistroUtc);