using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Abstractions.Security;
using LaCeleste.Application.Auth;
using LaCeleste.Application.Auth.Dtos;
using LaCeleste.Infrastructure.Persistence;
using LaCeleste.Infrastructure.Persistence.Repositories;
using LaCeleste.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("Default");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Falta la cadena de conexión 'Default'. Configurala con: dotnet user-secrets set \"ConnectionStrings:Default\" \"...\"");
}

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Falta la sección 'Jwt' en la configuración.");

if (string.IsNullOrWhiteSpace(jwtOptions.Issuer) ||
    string.IsNullOrWhiteSpace(jwtOptions.Audience) ||
    string.IsNullOrWhiteSpace(jwtOptions.Key) ||
    jwtOptions.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Configuración JWT incompleta. Se requieren Jwt:Issuer, Jwt:Audience y Jwt:Key (mínimo 32 caracteres).");
}

builder.Services.AddDbContext<LaCelesteDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IClienteRepository, EfClienteRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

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

app.MapGet("/api/me", async (
    ClaimsPrincipal user,
    IClienteRepository clientes,
    CancellationToken cancellationToken) =>
{
    var idClaim = user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

    if (!Guid.TryParse(idClaim, out var clienteId))
    {
        return Results.Unauthorized();
    }

    var cliente = await clientes.ObtenerPorIdAsync(clienteId, cancellationToken);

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
        activo = cliente.Activo,
        fechaRegistroUtc = cliente.FechaRegistroUtc
    });
}).RequireAuthorization();

app.Run();