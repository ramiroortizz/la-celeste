using LaCeleste.Application.Puntos;
using LaCeleste.Application.Puntos.Dtos;

namespace LaCeleste.Api.Endpoints;

internal static class PuntosEndpoints
{
    public static IEndpointRouteBuilder MapPuntosEndpoints(this IEndpointRouteBuilder app)
    {
        var puntos = app.MapGroup("/api/puntos").RequireAuthorization();

        puntos.MapPost("/acreditar", async (
            RegistrarMovimientoRequest request,
            IPuntosService puntosService,
            CancellationToken cancellationToken) =>
        {
            var result = await puntosService.AcreditarAsync(request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode switch
            {
                "validation_failed" => Results.ValidationProblem(result.Errors),
                "cliente_no_encontrado" => Results.NotFound(),
                "cuenta_inactiva" => Results.Problem(
                    title: "Cuenta inactiva",
                    statusCode: StatusCodes.Status403Forbidden),
                "referencia_duplicada" => Results.Problem(
                    title: "Operación duplicada",
                    detail: "Ya existe un movimiento con esa referencia.",
                    statusCode: StatusCodes.Status409Conflict),
                "conflicto_concurrencia" => Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El saldo cambió mientras se procesaba la operación. Reintentá.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo acreditar puntos",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        }).RequireAuthorization("Staff");

        puntos.MapPost("/debitar", async (
            RegistrarMovimientoRequest request,
            IPuntosService puntosService,
            CancellationToken cancellationToken) =>
        {
            var result = await puntosService.DebitarAsync(request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode switch
            {
                "validation_failed" => Results.ValidationProblem(result.Errors),
                "cliente_no_encontrado" => Results.NotFound(),
                "cuenta_inactiva" => Results.Problem(
                    title: "Cuenta inactiva",
                    statusCode: StatusCodes.Status403Forbidden),
                "saldo_insuficiente" => Results.Problem(
                    title: "Saldo insuficiente",
                    detail: "El cliente no tiene puntos suficientes para esa operación.",
                    statusCode: StatusCodes.Status409Conflict),
                "referencia_duplicada" => Results.Problem(
                    title: "Operación duplicada",
                    detail: "Ya existe un movimiento con esa referencia.",
                    statusCode: StatusCodes.Status409Conflict),
                "conflicto_concurrencia" => Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El saldo cambió mientras se procesaba la operación. Reintentá.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo debitar puntos",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        }).RequireAuthorization("Staff");

        puntos.MapGet("/historial", async (
            HttpContext httpContext,
            int? pagina,
            int? tamano,
            IPuntosService puntosService,
            CancellationToken cancellationToken) =>
        {
            var clienteId = httpContext.User.ObtenerClienteId();

            if (clienteId is null)
            {
                return Results.Unauthorized();
            }

            var result = await puntosService.HistorialAsync(
                clienteId.Value,
                pagina ?? 1,
                tamano ?? 20,
                cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode == "validation_failed"
                ? Results.ValidationProblem(result.Errors)
                : Results.Problem(
                    title: "No se pudo obtener el historial",
                    statusCode: StatusCodes.Status400BadRequest);
        });

        return app;
    }
}