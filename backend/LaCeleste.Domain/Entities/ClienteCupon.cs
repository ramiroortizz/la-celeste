using LaCeleste.Domain.Enums;

namespace LaCeleste.Domain.Entities;

public sealed class ClienteCupon
{
    public Guid Id { get; private set; }
    public Guid ClienteId { get; private set; }
    public Guid CuponId { get; private set; }
    public DateTime FechaAsignacionUtc { get; private set; }
    public DateTime? FechaUsoUtc { get; private set; }
    public EstadoCuponCliente Estado { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private ClienteCupon()
    {
    }

    public static ClienteCupon Asignar(Guid clienteId, Guid cuponId, DateTime fechaAsignacionUtc)
    {
        if (clienteId == Guid.Empty)
            throw new ArgumentException("El cliente es obligatorio.", nameof(clienteId));

        if (cuponId == Guid.Empty)
            throw new ArgumentException("El cupón es obligatorio.", nameof(cuponId));

        return new ClienteCupon
        {
            Id = Guid.NewGuid(),
            ClienteId = clienteId,
            CuponId = cuponId,
            FechaAsignacionUtc = fechaAsignacionUtc,
            Estado = EstadoCuponCliente.Disponible
        };
    }

    public void MarcarUsado(DateTime fechaUsoUtc)
    {
        if (Estado != EstadoCuponCliente.Disponible)
            throw new InvalidOperationException("El cupón no está disponible.");

        Estado = EstadoCuponCliente.Usado;
        FechaUsoUtc = fechaUsoUtc;
    }

    public void MarcarVencido()
    {
        if (Estado == EstadoCuponCliente.Disponible)
            Estado = EstadoCuponCliente.Vencido;
    }
}