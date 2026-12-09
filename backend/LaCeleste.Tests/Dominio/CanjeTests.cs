using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;

namespace LaCeleste.Tests.Dominio;

public sealed class CanjeTests
{
    private static readonly DateTime FechaCanje = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void MarcarEntregado_dos_veces_lanza()
    {
        var canje = CrearCanje();
        canje.MarcarEntregado();

        Assert.Throws<InvalidOperationException>(() => canje.MarcarEntregado());
        Assert.Equal(EstadoCanje.Entregado, canje.Estado);
    }

    [Fact]
    public void Cancelar_un_canje_entregado_lanza()
    {
        var canje = CrearCanje();
        canje.MarcarEntregado();

        Assert.Throws<InvalidOperationException>(() => canje.Cancelar());
        Assert.Equal(EstadoCanje.Entregado, canje.Estado);
    }

    [Fact]
    public void Cancelar_un_canje_pendiente_lo_marca_cancelado()
    {
        var canje = CrearCanje();

        canje.Cancelar();

        Assert.Equal(EstadoCanje.Cancelado, canje.Estado);
    }

    private static Canje CrearCanje() =>
        Canje.Crear(Guid.NewGuid(), Guid.NewGuid(), 100, "clave-idempotencia", FechaCanje);
}
