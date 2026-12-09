using LaCeleste.Domain.Entities;

namespace LaCeleste.Tests.Dominio;

public sealed class ClienteTests
{
    private static readonly DateTime FechaRegistro = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void DebitarPuntos_con_saldo_insuficiente_lanza_y_no_modifica_el_saldo()
    {
        var cliente = CrearCliente();
        cliente.AcreditarPuntos(50);

        var excepcion = Assert.Throws<InvalidOperationException>(() => cliente.DebitarPuntos(100));

        Assert.Equal("Saldo de puntos insuficiente.", excepcion.Message);
        Assert.Equal(50, cliente.SaldoPuntos);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void AcreditarPuntos_con_cantidad_no_positiva_lanza(int cantidad)
    {
        var cliente = CrearCliente();

        Assert.Throws<ArgumentOutOfRangeException>(() => cliente.AcreditarPuntos(cantidad));
        Assert.Equal(0, cliente.SaldoPuntos);
    }

    [Fact]
    public void DebitarPuntos_dentro_del_saldo_descuenta()
    {
        var cliente = CrearCliente();
        cliente.AcreditarPuntos(150);

        cliente.DebitarPuntos(100);

        Assert.Equal(50, cliente.SaldoPuntos);
    }

    private static Cliente CrearCliente() =>
        Cliente.Crear("Ana", "Perez", "ana@correo.com", "hash-de-prueba", FechaRegistro);
}
