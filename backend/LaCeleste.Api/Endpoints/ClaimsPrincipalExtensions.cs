using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace LaCeleste.Api.Endpoints;

internal static class ClaimsPrincipalExtensions
{
    public static Guid? ObtenerClienteId(this ClaimsPrincipal user)
    {
        var idClaim = user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        return Guid.TryParse(idClaim, out var clienteId) ? clienteId : null;
    }
}