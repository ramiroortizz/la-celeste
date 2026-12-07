namespace LaCeleste.Application.Auth.Dtos;

public sealed record RegistroRequest(string Nombre, string Apellido, string Email, string Password);