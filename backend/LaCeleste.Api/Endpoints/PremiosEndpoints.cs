using LaCeleste.Application.Premios;
using LaCeleste.Application.Premios.Dtos;

namespace LaCeleste.Api.Endpoints;

internal static class PremiosEndpoints
{
    public static IEndpointRouteBuilder MapPremiosEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/premios", async (
            IPremiosService premiosService,
            CancellationToken cancellationToken) =>
        {
            var result = await premiosService.ListarActivosAsync(cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(
                    title: "No se pudo obtener el catálogo",
                    statusCode: StatusCodes.Status400BadRequest);
        }).RequireAuthorization();

        app.MapPost("/api/premios", async (
            CrearPremioRequest request,
            IPremiosService premiosService,
            CancellationToken cancellationToken) =>
        {
            var result = await premiosService.CrearAsync(request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Json(result.Value, statusCode: StatusCodes.Status201Created);
            }

            return result.ErrorCode == "validation_failed"
                ? Results.ValidationProblem(result.Errors)
                : Results.Problem(
                    title: "No se pudo crear el premio",
                    statusCode: StatusCodes.Status400BadRequest);
        }).RequireAuthorization("Staff");

        app.MapPatch("/api/premios/{premioId:guid}/stock", async (
            Guid premioId,
            ReponerStockRequest request,
            IPremiosService premiosService,
            CancellationToken cancellationToken) =>
        {
            var result = await premiosService.ReponerStockAsync(premioId, request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode switch
            {
                "validation_failed" => Results.ValidationProblem(result.Errors),
                "premio_no_encontrado" => Results.NotFound(),
                "conflicto_concurrencia" => Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El premio cambió mientras se procesaba la operación. Reintentá.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo reponer el stock",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        }).RequireAuthorization("Staff");

        app.MapPatch("/api/premios/{premioId:guid}/estado", async (
            Guid premioId,
            CambiarEstadoPremioRequest request,
            IPremiosService premiosService,
            CancellationToken cancellationToken) =>
        {
            var result = await premiosService.CambiarEstadoAsync(premioId, request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode switch
            {
                "premio_no_encontrado" => Results.NotFound(),
                "conflicto_concurrencia" => Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El premio cambió mientras se procesaba la operación. Reintentá.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo cambiar el estado",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        }).RequireAuthorization("Staff");

        return app;
    }
}