using LaCeleste.Domain.Enums;

namespace LaCeleste.Domain.Entities;

public sealed class Canje
{
    public Guid Id { get; private set; }
    public Guid ClienteId { get; private set; }
    public Guid PremioId { get; private set; }
    public int PuntosUtilizados { get; private set; }
    public DateTime FechaCanjeUtc { get; private set; }
    public EstadoCanje Estado { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private Canje()
    {
    }

    public static Canje Crear(
        Guid clienteId,
        Guid premioId,
        int puntosUtilizados,
        string idempotencyKey,
        DateTime fechaCanjeUtc)
    {
        if (clienteId == Guid.Empty)
            throw new ArgumentException("El cliente es obligatorio.", nameof(clienteId));

        if (premioId == Guid.Empty)
            throw new ArgumentException("El premio es obligatorio.", nameof(premioId));

        if (puntosUtilizados <= 0)
            throw new ArgumentOutOfRangeException(nameof(puntosUtilizados), "Los puntos deben ser mayores a cero.");

        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new ArgumentException("La clave de idempotencia es obligatoria.", nameof(idempotencyKey));

        return new Canje
        {
            Id = Guid.NewGuid(),
            ClienteId = clienteId,
            PremioId = premioId,
            PuntosUtilizados = puntosUtilizados,
            FechaCanjeUtc = fechaCanjeUtc,
            Estado = EstadoCanje.Pendiente,
            IdempotencyKey = idempotencyKey.Trim()
        };
    }

    public void MarcarEntregado()
    {
        if (Estado != EstadoCanje.Pendiente)
            throw new InvalidOperationException("Solo un canje pendiente puede marcarse como entregado.");

        Estado = EstadoCanje.Entregado;
    }

    public void Cancelar()
    {
        if (Estado == EstadoCanje.Entregado)
            throw new InvalidOperationException("Un canje entregado no puede cancelarse.");

        Estado = EstadoCanje.Cancelado;
    }
}