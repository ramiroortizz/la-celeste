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
                    title: "Configuration missing",
                    detail: "ConnectionStrings:Default is not set.",
                    statusCode: 500);
            }

            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);

                await using var command = new SqlCommand("SELECT DB_NAME()", connection);
                var database = (string?)await command.ExecuteScalarAsync(cancellationToken);

                return Results.Ok(new
                {
                    status = "ok",
                    database,
                    server = connection.DataSource
                });
            }
            catch (SqlException exception)
            {
                return Results.Problem(
                    title: "Database unavailable",
                    detail: exception.Message,
                    statusCode: 503);
            }
        });

        return app;
    }
}