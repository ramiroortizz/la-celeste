using LaCeleste.Application.Perfil;
using LaCeleste.Application.Perfil.Dtos;

namespace LaCeleste.Api.Endpoints;

internal static class PerfilEndpoints
{
    public static IEndpointRouteBuilder MapPerfilEndpoints(this IEndpointRouteBuilder app)
    {
        var perfil = app.MapGroup("/api/me").RequireAuthorization();

        perfil.MapGet("", async (
            HttpContext httpContext,
            IPerfilService perfilService,
            CancellationToken cancellationToken) =>
        {
            var clienteId = httpContext.User.ObtenerClienteId();

            if (clienteId is null)
            {
                return Results.Unauthorized();
            }

            var result = await perfilService.ObtenerAsync(clienteId.Value, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(
                    title: "No se pudo obtener el perfil",
                    statusCode: StatusCodes.Status404NotFound);
        });

        perfil.MapPatch("", async (
            HttpContext httpContext,
            ActualizarPerfilRequest request,
            IPerfilService perfilService,
            CancellationToken cancellationToken) =>
        {
            var clienteId = httpContext.User.ObtenerClienteId();

            if (clienteId is null)
            {
                return Results.Unauthorized();
            }

            var result = await perfilService.ActualizarAsync(clienteId.Value, request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode switch
            {
                "validation_failed" => Results.ValidationProblem(result.Errors),
                "cliente_no_encontrado" => Results.Problem(
                    title: "Cliente no encontrado",
                    statusCode: StatusCodes.Status404NotFound),
                "conflicto_concurrencia" => Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El perfil cambió mientras se procesaba la operación. Reintentá.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo actualizar el perfil",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        });

        return app;
    }
}