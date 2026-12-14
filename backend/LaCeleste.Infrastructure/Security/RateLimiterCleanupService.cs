using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LaCeleste.Infrastructure.Security;

public sealed class RateLimiterCleanupService : BackgroundService
{
    private readonly InMemoryRateLimiter _rateLimiter;
    private readonly ILogger<RateLimiterCleanupService> _logger;
    private readonly TimeSpan _intervalo = TimeSpan.FromMinutes(5);

    public RateLimiterCleanupService(InMemoryRateLimiter rateLimiter, ILogger<RateLimiterCleanupService> logger)
    {
        _rateLimiter = rateLimiter;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(_intervalo, stoppingToken);
            try
            {
                _rateLimiter.LimpiarExpirados();
                _logger.LogDebug("Limpieza de rate limit buckets expirados completada");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en limpieza de rate limiter");
            }
        }
    }
}