using LaCeleste.Domain.Enums;

namespace LaCeleste.Domain.Entities;

public sealed class MovimientoPuntos
{
    public Guid Id { get; private set; }
    public Guid ClienteId { get; private set; }
    public TipoMovimiento Tipo { get; private set; }
    public int Cantidad { get; private set; }
    public string Descripcion { get; private set; } = string.Empty;
    public string? ReferenciaOperacion { get; private set; }
    public DateTime FechaCreacionUtc { get; private set; }

    private MovimientoPuntos()
    {
    }

    public static MovimientoPuntos Crear(
        Guid clienteId,
        TipoMovimiento tipo,
        int cantidad,
        string descripcion,
        string? referenciaOperacion,
        DateTime fechaCreacionUtc)
    {
        if (clienteId == Guid.Empty)
            throw new ArgumentException("El cliente es obligatorio.", nameof(clienteId));

        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor a cero.");

        if (string.IsNullOrWhiteSpace(descripcion))
            throw new ArgumentException("La descripción es obligatoria.", nameof(descripcion));

        return new MovimientoPuntos
        {
            Id = Guid.NewGuid(),
            ClienteId = clienteId,
            Tipo = tipo,
            Cantidad = cantidad,
            Descripcion = descripcion.Trim(),
            ReferenciaOperacion = string.IsNullOrWhiteSpace(referenciaOperacion) ? null : referenciaOperacion.Trim(),
            FechaCreacionUtc = fechaCreacionUtc
        };
    }
}