using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;

namespace LaCeleste.Tests.Dominio;

public sealed class ClienteCuponTests
{
    private static readonly DateTime FechaAsignacion = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void MarcarUsado_dos_veces_lanza()
    {
        var asignacion = CrearAsignacion();
        asignacion.MarcarUsado(FechaAsignacion);

        Assert.Throws<InvalidOperationException>(() => asignacion.MarcarUsado(FechaAsignacion.AddMinutes(5)));
        Assert.Equal(EstadoCuponCliente.Usado, asignacion.Estado);
        Assert.Equal(FechaAsignacion, asignacion.FechaUsoUtc);
    }

    [Fact]
    public void Asignar_deja_el_cupon_disponible()
    {
        var asignacion = CrearAsignacion();

        Assert.Equal(EstadoCuponCliente.Disponible, asignacion.Estado);
        Assert.Null(asignacion.FechaUsoUtc);
    }

    private static ClienteCupon CrearAsignacion() =>
        ClienteCupon.Asignar(Guid.NewGuid(), Guid.NewGuid(), FechaAsignacion);
}
