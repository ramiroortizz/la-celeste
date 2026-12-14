using System.Text;
using LaCeleste.Api.Endpoints;
using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Abstractions.Security;
using LaCeleste.Application.Auth;
using LaCeleste.Application.Canjes;
using LaCeleste.Application.Puntos;
using LaCeleste.Application.Premios;
using LaCeleste.Infrastructure.Persistence;
using LaCeleste.Infrastructure.Persistence.Repositories;
using LaCeleste.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using LaCeleste.Application.Cupones;
using LaCeleste.Application.Perfil;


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

// Rate limiting - en memoria (para producción usar Redis)
builder.Services.AddSingleton<IRateLimiter, InMemoryRateLimiter>();
builder.Services.AddHostedService<RateLimiterCleanupService>();

builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<IClienteRepository, EfClienteRepository>();
builder.Services.AddScoped<IMovimientoPuntosRepository, EfMovimientoPuntosRepository>();
builder.Services.AddScoped<IPremioRepository, EfPremioRepository>();
builder.Services.AddScoped<ICanjeRepository, EfCanjeRepository>();
builder.Services.AddScoped<ICuponRepository, EfCuponRepository>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPuntosService, PuntosService>();
builder.Services.AddScoped<IPremiosService, PremiosService>();
builder.Services.AddScoped<ICanjesService, CanjesService>();
builder.Services.AddScoped<ICuponesService, CuponesService>();
builder.Services.AddScoped<IPerfilService, PerfilService>();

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

app.MapHealthEndpoints();
app.MapAuthEndpoints();
app.MapPerfilEndpoints();
app.MapPuntosEndpoints();
app.MapPremiosEndpoints();
app.MapCanjesEndpoints();
app.MapCuponesEndpoints();

app.Run();