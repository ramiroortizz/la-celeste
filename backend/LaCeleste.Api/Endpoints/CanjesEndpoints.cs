using LaCeleste.Application.Canjes;
using LaCeleste.Application.Canjes.Dtos;

namespace LaCeleste.Api.Endpoints;

internal static class CanjesEndpoints
{
    public static IEndpointRouteBuilder MapCanjesEndpoints(this IEndpointRouteBuilder app)
    {
        var canjes = app.MapGroup("/api/canjes").RequireAuthorization();

        canjes.MapPost("", async (
            HttpContext httpContext,
            CanjearRequest request,
            ICanjesService canjesService,
            CancellationToken cancellationToken) =>
        {
            var clienteId = httpContext.User.ObtenerClienteId();

            if (clienteId is null)
            {
                return Results.Unauthorized();
            }

            var result = await canjesService.CanjearAsync(clienteId.Value, request, cancellationToken);

            if (result.IsSuccess && result.Value is not null)
            {
                var statusCode = result.Value.Repetido
                    ? StatusCodes.Status200OK
                    : StatusCodes.Status201Created;

                return Results.Json(result.Value, statusCode: statusCode);
            }

            return result.ErrorCode switch
            {
                "validation_failed" => Results.ValidationProblem(result.Errors),
                "cliente_no_encontrado" => Results.NotFound(),
                "cuenta_inactiva" => Results.Problem(
                    title: "Cuenta inactiva",
                    statusCode: StatusCodes.Status403Forbidden),
                "premio_no_encontrado" => Results.Problem(
                    title: "Premio no encontrado",
                    statusCode: StatusCodes.Status404NotFound),
                "premio_inactivo" => Results.Problem(
                    title: "Premio no disponible",
                    detail: "Ese premio ya no está disponible en el catálogo.",
                    statusCode: StatusCodes.Status409Conflict),
                "sin_stock" => Results.Problem(
                    title: "Sin stock",
                    detail: "No queda stock de ese premio.",
                    statusCode: StatusCodes.Status409Conflict),
                "saldo_insuficiente" => Results.Problem(
                    title: "Saldo insuficiente",
                    detail: "No tenés puntos suficientes para ese canje.",
                    statusCode: StatusCodes.Status409Conflict),
                "referencia_duplicada" => Results.Problem(
                    title: "Operación duplicada",
                    statusCode: StatusCodes.Status409Conflict),
                "conflicto_concurrencia" => Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El premio o tu saldo cambió mientras se procesaba el canje. Reintentá.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo realizar el canje",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        });

        canjes.MapGet("", async (
            HttpContext httpContext,
            ICanjesService canjesService,
            CancellationToken cancellationToken) =>
        {
            var clienteId = httpContext.User.ObtenerClienteId();

            if (clienteId is null)
            {
                return Results.Unauthorized();
            }

            var result = await canjesService.ListarPorClienteAsync(clienteId.Value, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(
                    title: "No se pudo obtener el historial de canjes",
                    statusCode: StatusCodes.Status400BadRequest);
        });

        canjes.MapGet("/pendientes", async (
            ICanjesService canjesService,
            CancellationToken cancellationToken) =>
        {
            var result = await canjesService.ListarPendientesAsync(cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(
                    title: "No se pudieron obtener los canjes pendientes",
                    statusCode: StatusCodes.Status400BadRequest);
        }).RequireAuthorization("Staff");

        canjes.MapPatch("/{canjeId:guid}/entregar", async (
            Guid canjeId,
            ICanjesService canjesService,
            CancellationToken cancellationToken) =>
        {
            var result = await canjesService.MarcarEntregadoAsync(canjeId, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode switch
            {
                "canje_no_encontrado" => Results.NotFound(),
                "canje_no_entregable" => Results.Problem(
                    title: "Canje no entregable",
                    detail: "Solo un canje pendiente puede marcarse como entregado.",
                    statusCode: StatusCodes.Status409Conflict),
                "conflicto_concurrencia" => Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El canje cambió mientras se procesaba la operación. Reintentá.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo marcar el canje como entregado",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        }).RequireAuthorization("Staff");

        canjes.MapPatch("/{canjeId:guid}/cancelar", async (
            Guid canjeId,
            ICanjesService canjesService,
            CancellationToken cancellationToken) =>
        {
            var result = await canjesService.CancelarAsync(canjeId, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode switch
            {
                "canje_no_encontrado" => Results.NotFound(),
                "canje_no_cancelable" => Results.Problem(
                    title: "Canje no cancelable",
                    detail: "Solo un canje pendiente puede cancelarse.",
                    statusCode: StatusCodes.Status409Conflict),
                "cliente_no_encontrado" => Results.NotFound(),
                "premio_no_encontrado" => Results.NotFound(),
                "conflicto_concurrencia" => Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El canje cambió mientras se procesaba la operación. Reintentá.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo cancelar el canje",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        }).RequireAuthorization("Staff");

        return app;
    }
}