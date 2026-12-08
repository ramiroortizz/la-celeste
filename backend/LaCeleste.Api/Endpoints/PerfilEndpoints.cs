using LaCeleste.Application.Abstractions.Persistence;

namespace LaCeleste.Api.Endpoints;

internal static class PerfilEndpoints
{
    public static IEndpointRouteBuilder MapPerfilEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me", async (
            HttpContext httpContext,
            IClienteRepository clientes,
            CancellationToken cancellationToken) =>
        {
            var clienteId = httpContext.User.ObtenerClienteId();

            if (clienteId is null)
            {
                return Results.Unauthorized();
            }

            var cliente = await clientes.ObtenerPorIdAsync(clienteId.Value, cancellationToken);

            if (cliente is null)
            {
                return Results.NotFound();
            }

            return Results.Ok(new
            {
                id = cliente.Id,
                nombre = cliente.Nombre,
                apellido = cliente.Apellido,
                email = cliente.Email,
                saldoPuntos = cliente.SaldoPuntos,
                rol = cliente.Rol.ToString(),
                activo = cliente.Activo,
                fechaRegistroUtc = cliente.FechaRegistroUtc
            });
        }).RequireAuthorization();

        return app;
    }
}