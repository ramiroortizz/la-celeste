using LaCeleste.Domain.Enums;

namespace LaCeleste.Domain.Entities;

public sealed class Cliente
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Apellido { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime FechaRegistroUtc { get; private set; }
    public bool Activo { get; private set; }
    public int SaldoPuntos { get; private set; }
    public RolCliente Rol { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private Cliente()
    {
    }

    public static Cliente Crear(
        string nombre,
        string apellido,
        string email,
        string passwordHash,
        DateTime fechaRegistroUtc,
        RolCliente rol = RolCliente.Cliente)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es obligatorio.", nameof(nombre));

        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido es obligatorio.", nameof(apellido));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("El email es obligatorio.", nameof(email));

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("El hash de contraseña es obligatorio.", nameof(passwordHash));

        return new Cliente
        {
            Id = Guid.NewGuid(),
            Nombre = nombre.Trim(),
            Apellido = apellido.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            FechaRegistroUtc = fechaRegistroUtc,
            Activo = true,
            SaldoPuntos = 0,
            Rol = rol
        };
    }

    public void ActualizarPerfil(string nombre, string apellido)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es obligatorio.", nameof(nombre));

        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido es obligatorio.", nameof(apellido));

        Nombre = nombre.Trim();
        Apellido = apellido.Trim();
    }

    public void AcreditarPuntos(int cantidad)
    {
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor a cero.");

        SaldoPuntos += cantidad;
    }

    public void DebitarPuntos(int cantidad)
    {
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser mayor a cero.");

        if (SaldoPuntos < cantidad)
            throw new InvalidOperationException("Saldo de puntos insuficiente.");

        SaldoPuntos -= cantidad;
    }

    public void CambiarRol(RolCliente rol) => Rol = rol;

    public void Desactivar() => Activo = false;
}