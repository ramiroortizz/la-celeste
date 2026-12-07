namespace LaCeleste.Domain.Entities;

public sealed class Cupon
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;
    public string Codigo { get; private set; } = string.Empty;
    public DateTime FechaInicioUtc { get; private set; }
    public DateTime FechaVencimientoUtc { get; private set; }
    public bool Activo { get; private set; }

    private Cupon()
    {
    }

    public static Cupon Crear(
        string nombre,
        string descripcion,
        string codigo,
        DateTime fechaInicioUtc,
        DateTime fechaVencimientoUtc)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es obligatorio.", nameof(nombre));

        if (string.IsNullOrWhiteSpace(codigo))
            throw new ArgumentException("El código es obligatorio.", nameof(codigo));

        if (fechaVencimientoUtc <= fechaInicioUtc)
            throw new ArgumentException("El vencimiento debe ser posterior al inicio.", nameof(fechaVencimientoUtc));

        return new Cupon
        {
            Id = Guid.NewGuid(),
            Nombre = nombre.Trim(),
            Descripcion = descripcion.Trim(),
            Codigo = codigo.Trim().ToUpperInvariant(),
            FechaInicioUtc = fechaInicioUtc,
            FechaVencimientoUtc = fechaVencimientoUtc,
            Activo = true
        };
    }

    public bool EstaVigente(DateTime ahoraUtc) =>
        Activo && ahoraUtc >= FechaInicioUtc && ahoraUtc <= FechaVencimientoUtc;
}