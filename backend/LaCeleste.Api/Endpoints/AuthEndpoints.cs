using LaCeleste.Application.Auth;
using LaCeleste.Application.Auth.Dtos;

namespace LaCeleste.Api.Endpoints;

internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");

        auth.MapPost("/register", async (
            RegistroRequest request,
            IAuthService authService,
            CancellationToken cancellationToken) =>
        {
            var result = await authService.RegistrarAsync(request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Json(result.Value, statusCode: StatusCodes.Status201Created);
            }

            if (result.ErrorCode == "validation_failed")
            {
                return Results.ValidationProblem(result.Errors);
            }

            return Results.Problem(
                title: "No se pudo registrar el cliente",
                statusCode: StatusCodes.Status400BadRequest);
        });

        auth.MapPost("/login", async (
            LoginRequest request,
            IAuthService authService,
            CancellationToken cancellationToken) =>
        {
            var result = await authService.LoginAsync(request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            return result.ErrorCode switch
            {
                "validation_failed" => Results.ValidationProblem(result.Errors),
                "credenciales_invalidas" => Results.Problem(
                    title: "Credenciales inválidas",
                    detail: "El correo o la contraseña son incorrectos.",
                    statusCode: StatusCodes.Status401Unauthorized),
                "cuenta_inactiva" => Results.Problem(
                    title: "Cuenta inactiva",
                    detail: "La cuenta está deshabilitada.",
                    statusCode: StatusCodes.Status403Forbidden),
                _ => Results.Problem(
                    title: "No se pudo iniciar sesión",
                    statusCode: StatusCodes.Status400BadRequest)
            };
        });

        return app;
    }
}