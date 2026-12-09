using LaCeleste.Application.Puntos.Dtos;
using LaCeleste.Domain.Enums;
using LaCeleste.Tests.Infraestructura;

namespace LaCeleste.Tests.Aplicacion;

public sealed class PuntosServiceTests
{
    [Fact]
    public async Task Acreditar_actualiza_el_saldo_y_registra_el_movimiento()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 100);
        var servicio = escenario.CrearServicioDePuntos();

        var resultado = await servicio.AcreditarAsync(
            new RegistrarMovimientoRequest(cliente.Id, 50, "Compra en el local", "ticket-1"));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(150, resultado.Value!.SaldoPuntos);
        Assert.Equal(150, escenario.Persistencia.ClienteGuardado(cliente.Id)!.SaldoPuntos);

        var movimiento = Assert.Single(escenario.Persistencia.Movimientos);
        Assert.Equal(TipoMovimiento.Credito, movimiento.Tipo);
        Assert.Equal(50, movimiento.Cantidad);
        Assert.Equal("ticket-1", movimiento.ReferenciaOperacion);
    }

    [Fact]
    public async Task Debitar_actualiza_el_saldo_y_registra_el_movimiento()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 100);
        var servicio = escenario.CrearServicioDePuntos();

        var resultado = await servicio.DebitarAsync(
            new RegistrarMovimientoRequest(cliente.Id, 40, "Ajuste manual", null));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(60, resultado.Value!.SaldoPuntos);
        Assert.Equal(60, escenario.Persistencia.ClienteGuardado(cliente.Id)!.SaldoPuntos);

        var movimiento = Assert.Single(escenario.Persistencia.Movimientos);
        Assert.Equal(TipoMovimiento.Debito, movimiento.Tipo);
        Assert.Equal(40, movimiento.Cantidad);
    }

    [Fact]
    public async Task Historial_con_pagina_menor_a_uno_devuelve_validation_failed()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 100);
        var servicio = escenario.CrearServicioDePuntos();

        var resultado = await servicio.HistorialAsync(cliente.Id, 0, 20);

        Assert.False(resultado.IsSuccess);
        Assert.Equal("validation_failed", resultado.ErrorCode);
        Assert.Contains("pagina", resultado.Errors.Keys);
    }

    [Fact]
    public async Task Historial_con_tamano_mayor_a_cien_devuelve_validation_failed()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 100);
        var servicio = escenario.CrearServicioDePuntos();

        var resultado = await servicio.HistorialAsync(cliente.Id, 1, 101);

        Assert.False(resultado.IsSuccess);
        Assert.Equal("validation_failed", resultado.ErrorCode);
        Assert.Contains("tamano", resultado.Errors.Keys);
    }

    [Fact]
    public async Task Historial_pagina_los_movimientos_del_mas_reciente_al_mas_viejo()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 100);
        var ahora = escenario.Ahora.UtcDateTime;
        escenario.AgregarMovimiento(cliente.Id, TipoMovimiento.Credito, 10, ahora.AddMinutes(-3));
        escenario.AgregarMovimiento(cliente.Id, TipoMovimiento.Credito, 20, ahora.AddMinutes(-2));
        escenario.AgregarMovimiento(cliente.Id, TipoMovimiento.Debito, 30, ahora.AddMinutes(-1));
        var servicio = escenario.CrearServicioDePuntos();

        var resultado = await servicio.HistorialAsync(cliente.Id, 1, 2);

        Assert.True(resultado.IsSuccess);
        var historial = Assert.IsType<HistorialResponse>(resultado.Value);
        Assert.Equal(1, historial.Pagina);
        Assert.Equal(2, historial.Tamano);
        Assert.Equal(3, historial.Total);
        Assert.Equal(2, historial.Items.Count);
        Assert.Equal(ahora.AddMinutes(-1), historial.Items[0].FechaCreacionUtc);
    }
}
