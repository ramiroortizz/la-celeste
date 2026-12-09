using Microsoft.Data.SqlClient;

namespace LaCeleste.Api.Endpoints;

internal static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", async (IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            var connectionString = configuration.GetConnectionString("Default");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return Results.Problem(
                    title: "Service unavailable",
                    statusCode: 503);
            }

            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);

                return Results.Ok(new { status = "ok" });
            }
            catch (SqlException)
            {
                return Results.Problem(
                    title: "Service unavailable",
                    statusCode: 503);
            }
        });

        return app;
    }
}
