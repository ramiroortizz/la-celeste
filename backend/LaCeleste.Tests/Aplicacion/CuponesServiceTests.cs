using LaCeleste.Domain.Enums;
using LaCeleste.Tests.Infraestructura;

namespace LaCeleste.Tests.Aplicacion;

public sealed class CuponesServiceTests
{
    [Fact]
    public async Task Usar_un_cupon_vencido_lo_marca_vencido_y_devuelve_cupon_vencido()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente();
        var cupon = escenario.AgregarCupon(
            new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2020, 12, 31, 23, 59, 59, DateTimeKind.Utc));
        var asignacion = escenario.AgregarAsignacion(cliente.Id, cupon.Id);
        var servicio = escenario.CrearServicioDeCupones();

        var resultado = await servicio.UsarAsync(cliente.Id, asignacion.Id);

        Assert.False(resultado.IsSuccess);
        Assert.Equal("cupon_vencido", resultado.ErrorCode);
        Assert.Equal(EstadoCuponCliente.Vencido, escenario.Persistencia.AsignacionGuardada(asignacion.Id)!.Estado);
        Assert.Equal(1, escenario.UnitOfWork.Guardados);
    }

    [Fact]
    public async Task Usar_un_cupon_disponible_y_vigente_lo_marca_usado()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente();
        var cupon = escenario.AgregarCupon(
            escenario.Ahora.UtcDateTime.AddDays(-1),
            escenario.Ahora.UtcDateTime.AddDays(1));
        var asignacion = escenario.AgregarAsignacion(cliente.Id, cupon.Id);
        var servicio = escenario.CrearServicioDeCupones();

        var resultado = await servicio.UsarAsync(cliente.Id, asignacion.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Equal("Usado", resultado.Value!.Estado);
        Assert.Equal(escenario.Ahora.UtcDateTime, resultado.Value.FechaUsoUtc);

        var guardada = escenario.Persistencia.AsignacionGuardada(asignacion.Id)!;
        Assert.Equal(EstadoCuponCliente.Usado, guardada.Estado);
        Assert.Equal(escenario.Ahora.UtcDateTime, guardada.FechaUsoUtc);
        Assert.Equal(1, escenario.UnitOfWork.Guardados);
    }
}
