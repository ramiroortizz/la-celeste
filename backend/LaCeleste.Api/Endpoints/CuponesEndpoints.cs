using LaCeleste.Application.Cupones;
using LaCeleste.Application.Cupones.Dtos;

namespace LaCeleste.Api.Endpoints;

internal static class CuponesEndpoints
{
    public static IEndpointRouteBuilder MapCuponesEndpoints(this IEndpointRouteBuilder app)
    {
        var cupones = app.MapGroup("/api/cupones").RequireAuthorization();

        cupones.MapPost("", async (
            CrearCuponRequest request,
            ICuponesService cuponesService,
            CancellationToken cancellationToken) =>
        {
            var result = await cuponesService.CrearCuponAsync(request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Json(result.Value, statusCode: StatusCodes.Status201Created);
            }

            return result.ErrorCode switch
            {
                "validation_failed" => Results.ValidationProblem(result.Errors),
                "codigo_duplicado" => Results.Problem(
                    title: "Código duplicado",
                    detail: "Ya existe un cupón con ese código.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo crear el cupón",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        }).RequireAuthorization("Staff");

        cupones.MapGet("", async (
            ICuponesService cuponesService,
            CancellationToken cancellationToken) =>
        {
            var result = await cuponesService.ListarCuponesAsync(cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(
                    title: "No se pudieron obtener los cupones",
                    statusCode: StatusCodes.Status400BadRequest);
        }).RequireAuthorization("Staff");

        cupones.MapPost("/{cuponId:guid}/asignar", async (
            Guid cuponId,
            AsignarCuponRequest request,
            ICuponesService cuponesService,
            CancellationToken cancellationToken) =>
        {
            var result = await cuponesService.AsignarAsync(cuponId, request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Json(result.Value, statusCode: StatusCodes.Status201Created);
            }

            return result.ErrorCode switch
            {
                "validation_failed" => Results.ValidationProblem(result.Errors),
                "cupon_no_encontrado" => Results.Problem(
                    title: "Cupón no encontrado",
                    statusCode: StatusCodes.Status404NotFound),
                "cliente_no_encontrado" => Results.Problem(
                    title: "Cliente no encontrado",
                    statusCode: StatusCodes.Status404NotFound),
                "cupon_no_vigente" => Results.Problem(
                    title: "Cupón no vigente",
                    detail: "No se puede asignar un cupón vencido o inactivo.",
                    statusCode: StatusCodes.Status409Conflict),
                "cupon_ya_asignado" => Results.Problem(
                    title: "Cupón ya asignado",
                    detail: "El cliente ya tiene ese cupón.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo asignar el cupón",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        }).RequireAuthorization("Staff");

        cupones.MapGet("/mios", async (
            HttpContext httpContext,
            ICuponesService cuponesService,
            CancellationToken cancellationToken) =>
        {
            var clienteId = httpContext.User.ObtenerClienteId();

            if (clienteId is null)
            {
                return Results.Unauthorized();
            }

            var result = await cuponesService.ListarMisCuponesAsync(clienteId.Value, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(
                    title: "No se pudieron obtener tus cupones",
                    statusCode: StatusCodes.Status400BadRequest);
        });

        cupones.MapPatch("/mios/{clienteCuponId:guid}/usar", async (
            Guid clienteCuponId,
            HttpContext httpContext,
            ICuponesService cuponesService,
            CancellationToken cancellationToken) =>
        {
            var clienteId = httpContext.User.ObtenerClienteId();

            if (clienteId is null)
            {
                return Results.Unauthorized();
            }

            var result = await cuponesService.UsarAsync(
                clienteId.Value,
                clienteCuponId,
                cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode switch
            {
                "cupon_no_encontrado" => Results.Problem(
                    title: "Cupón no encontrado",
                    statusCode: StatusCodes.Status404NotFound),
                "cupon_no_disponible" => Results.Problem(
                    title: "Cupón no disponible",
                    detail: "El cupón ya fue usado o venció.",
                    statusCode: StatusCodes.Status409Conflict),
                "cupon_vencido" => Results.Problem(
                    title: "Cupón vencido",
                    detail: "El cupón está vencido o ya no está vigente.",
                    statusCode: StatusCodes.Status409Conflict),
                "conflicto_concurrencia" => Results.Problem(
                    title: "Conflicto de concurrencia",
                    detail: "El cupón cambió mientras se procesaba la operación. Reintentá.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(
                    title: "No se pudo usar el cupón",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        });

        return app;
    }
}