using LaCeleste.Domain.Entities;

namespace LaCeleste.Application.Abstractions.Security;

public sealed record TokenAcceso(string Valor, DateTime ExpiraUtc);

public interface IJwtTokenGenerator
{
    TokenAcceso Generar(Cliente cliente);
}