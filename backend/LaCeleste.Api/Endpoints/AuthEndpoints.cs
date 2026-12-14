using LaCeleste.Application.Abstractions.Security;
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
            HttpContext httpContext,
            LoginRequest request,
            IAuthService authService,
            IRateLimiter rateLimiter,
            CancellationToken cancellationToken) =>
        {
            // 1. Obtener IP real (considera proxies/load balancers)
            var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(forwardedFor))
            {
                ip = forwardedFor.Split(',')[0].Trim(); // primera IP de la cadena
            }

            // 2. Normalizar email (igual que en AuthService)
            var emailNormalizado = request.Email?.Trim().ToLowerInvariant() ?? "";

            // 3. Verificar rate limit POR IP (5 requests / 15 min)
            var ipResult = await rateLimiter.IntentarAsync(
                key: $"login:ip:{ip}",
                maxIntentos: 5,
                ventana: TimeSpan.FromMinutes(15),
                ct: cancellationToken);

            if (!ipResult.Permitido)
            {
                httpContext.Response.Headers["Retry-After"] = ((int)(ipResult.VentanaExpiraUtc - DateTimeOffset.UtcNow).TotalSeconds).ToString();
                return Results.Problem(
                    title: "Demasiados intentos",
                    detail: ipResult.Detalle,
                    statusCode: StatusCodes.Status429TooManyRequests);
            }

            // 4. Verificar rate limit POR EMAIL (3 requests / 15 min) — más estricto
            if (!string.IsNullOrWhiteSpace(emailNormalizado))
            {
                var emailResult = await rateLimiter.IntentarAsync(
                    key: $"login:email:{emailNormalizado}",
                    maxIntentos: 3,
                    ventana: TimeSpan.FromMinutes(15),
                    ct: cancellationToken);

                if (!emailResult.Permitido)
                {
                    httpContext.Response.Headers["Retry-After"] = ((int)(emailResult.VentanaExpiraUtc - DateTimeOffset.UtcNow).TotalSeconds).ToString();
                    return Results.Problem(
                        title: "Demasiados intentos para esta cuenta",
                        detail: emailResult.Detalle,
                        statusCode: StatusCodes.Status429TooManyRequests);
                }
            }

            // 5. Si pasa ambos, continuar con login normal
            var result = await authService.LoginAsync(request, cancellationToken);

            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            // 6. En credenciales inválidas: NO consumir intento extra (ya se contó arriba)
            //    pero podrías querer no revelar si el email existe → mismo mensaje genérico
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