namespace LaCeleste.Domain.Entities;

public sealed class Premio
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;
    public int CostoPuntos { get; private set; }
    public int Stock { get; private set; }
    public bool Activo { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private Premio()
    {
    }

    public static Premio Crear(string nombre, string descripcion, int costoPuntos, int stock)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es obligatorio.", nameof(nombre));

        if (costoPuntos <= 0)
            throw new ArgumentOutOfRangeException(nameof(costoPuntos), "El costo debe ser mayor a cero.");

        if (stock < 0)
            throw new ArgumentOutOfRangeException(nameof(stock), "El stock no puede ser negativo.");

        return new Premio
        {
            Id = Guid.NewGuid(),
            Nombre = nombre.Trim(),
            Descripcion = descripcion.Trim(),
            CostoPuntos = costoPuntos,
            Stock = stock,
            Activo = true
        };
    }

    public void DescontarStock(int cantidad = 1)
    {
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor a cero.");

        if (Stock < cantidad)
            throw new InvalidOperationException("Stock insuficiente.");

        Stock -= cantidad;
    }

    public void ReponerStock(int cantidad = 1)
    {
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor a cero.");

        Stock += cantidad;
    }

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;
}