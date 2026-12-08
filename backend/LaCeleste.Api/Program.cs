using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Abstractions.Security;
using LaCeleste.Application.Auth;
using LaCeleste.Application.Auth.Dtos;
using LaCeleste.Application.Premios;
using LaCeleste.Application.Premios.Dtos;
using LaCeleste.Application.Puntos;
using LaCeleste.Application.Puntos.Dtos;
using LaCeleste.Infrastructure.Persistence;
using LaCeleste.Infrastructure.Persistence.Repositories;
using LaCeleste.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using LaCeleste.Application.Canjes;
using LaCeleste.Application.Canjes.Dtos;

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

builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<IClienteRepository, EfClienteRepository>();
builder.Services.AddScoped<IMovimientoPuntosRepository, EfMovimientoPuntosRepository>();
builder.Services.AddScoped<IPremioRepository, EfPremioRepository>();
builder.Services.AddScoped<ICanjeRepository, EfCanjeRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPuntosService, PuntosService>();
builder.Services.AddScoped<IPremiosService, PremiosService>();
builder.Services.AddScoped<ICanjesService, CanjesService>();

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

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Staff", policy => policy.RequireClaim("rol", "Staff"));
});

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
        rol = cliente.Rol.ToString(),
        activo = cliente.Activo,
        fechaRegistroUtc = cliente.FechaRegistroUtc
    });
}).RequireAuthorization();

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
    ClaimsPrincipal user,
    int? pagina,
    int? tamano,
    IPuntosService puntosService,
    CancellationToken cancellationToken) =>
{
    var idClaim = user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

    if (!Guid.TryParse(idClaim, out var clienteId))
    {
        return Results.Unauthorized();
    }

    var result = await puntosService.HistorialAsync(
        clienteId,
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
var canjes = app.MapGroup("/api/canjes").RequireAuthorization();

canjes.MapPost("", async (
    ClaimsPrincipal user,
    CanjearRequest request,
    ICanjesService canjesService,
    CancellationToken cancellationToken) =>
{
    var idClaim = user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

    if (!Guid.TryParse(idClaim, out var clienteId))
    {
        return Results.Unauthorized();
    }

    var result = await canjesService.CanjearAsync(clienteId, request, cancellationToken);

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
    ClaimsPrincipal user,
    ICanjesService canjesService,
    CancellationToken cancellationToken) =>
{
    var idClaim = user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

    if (!Guid.TryParse(idClaim, out var clienteId))
    {
        return Results.Unauthorized();
    }

    var result = await canjesService.ListarPorClienteAsync(clienteId, cancellationToken);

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
app.Run();