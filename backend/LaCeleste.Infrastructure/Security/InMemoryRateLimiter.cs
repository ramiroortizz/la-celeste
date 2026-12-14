using System.Collections.Concurrent;
using LaCeleste.Application.Abstractions.Security;
using Microsoft.Extensions.Logging;

namespace LaCeleste.Infrastructure.Security;

public sealed class InMemoryRateLimiter : IRateLimiter
{
    private readonly ConcurrentDictionary<string, RateLimitBucket> _buckets = new();
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<InMemoryRateLimiter> _logger;

    public InMemoryRateLimiter(TimeProvider timeProvider, ILogger<InMemoryRateLimiter> logger)
    {
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public Task<RateLimitResult> IntentarAsync(string key, int maxIntentos, TimeSpan ventana, CancellationToken ct = default)
    {
        var ahora = _timeProvider.GetUtcNow();
        var expira = ahora + ventana;

        // Obtiene o crea el bucket para esta clave
        var bucket = _buckets.AddOrUpdate(key,
            _ => new RateLimitBucket(1, expira),
            (_, existing) =>
            {
                // Si la ventana expiró, resetea
                if (existing.ExpiraUtc <= ahora)
                {
                    return new RateLimitBucket(1, expira);
                }
                // Incrementa contador
                return new RateLimitBucket(existing.Intentos + 1, existing.ExpiraUtc);
            });

        var permitido = bucket.Intentos <= maxIntentos;
        var restantes = Math.Max(0, maxIntentos - bucket.Intentos);

        if (!permitido)
        {
            _logger.LogWarning("Rate limit excedido para {Key}: {Intentos}/{Max} (expira {Expira})",
                key, bucket.Intentos, maxIntentos, bucket.ExpiraUtc);
        }

        return Task.FromResult(new RateLimitResult(
            Permitido: permitido,
            IntentosRestantes: restantes,
            VentanaExpiraUtc: bucket.ExpiraUtc,
            Detalle: permitido ? null : $"Demasiados intentos. Reintente después de {bucket.ExpiraUtc:HH:mm:ss} UTC."
        ));
    }

    // Limpieza periódica opcional (llamar desde un BackgroundService si querés)
    public void LimpiarExpirados()
    {
        var ahora = _timeProvider.GetUtcNow();
        foreach (var kvp in _buckets)
        {
            if (kvp.Value.ExpiraUtc <= ahora)
            {
                _buckets.TryRemove(kvp.Key, out _);
            }
        }
    }

    private sealed record RateLimitBucket(int Intentos, DateTimeOffset ExpiraUtc);
}