namespace LaCeleste.Application.Abstractions.Security;

public interface IRateLimiter
{
    /// <summary>
    /// Intenta consumir un intento para la clave dada.
    /// </summary>
    /// <param name="key">Clave única (ej: "login:ip:192.168.1.1" o "login:email:user@test.com")</param>
    /// <param name="maxIntentos">Máximo permitido en la ventana</param>
    /// <param name="ventana">Ventana de tiempo (ej: 15 min)</param>
    /// <returns>Resultado con si pasó, intentos restantes, y cuándo expira la ventana</returns>
    Task<RateLimitResult> IntentarAsync(string key, int maxIntentos, TimeSpan ventana, CancellationToken ct = default);
}

public sealed record RateLimitResult(
    bool Permitido,
    int IntentosRestantes,
    DateTimeOffset VentanaExpiraUtc,
    string? Detalle = null
)
{
    public static RateLimitResult Excedido(int intentosRestantes, DateTimeOffset expira, string detalle) =>
        new(false, intentosRestantes, expira, detalle);
}