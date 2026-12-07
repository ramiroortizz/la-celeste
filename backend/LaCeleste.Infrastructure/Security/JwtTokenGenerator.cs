using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LaCeleste.Application.Abstractions.Security;
using LaCeleste.Domain.Entities;
using Microsoft.IdentityModel.Tokens;

namespace LaCeleste.Infrastructure.Security;

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public JwtTokenGenerator(JwtOptions options, TimeProvider timeProvider)
    {
        _options = options;
        _timeProvider = timeProvider;
    }

    public TokenAcceso Generar(Cliente cliente)
    {
        var ahora = _timeProvider.GetUtcNow().UtcDateTime;
        var expira = ahora.AddMinutes(_options.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, cliente.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, cliente.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("nombre", cliente.Nombre),
            new("apellido", cliente.Apellido),
            new("rol", cliente.Rol.ToString())
        };

        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: ahora,
            expires: expira,
            signingCredentials: credenciales);

        return new TokenAcceso(new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}