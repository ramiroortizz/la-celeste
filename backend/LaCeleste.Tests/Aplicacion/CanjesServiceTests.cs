using LaCeleste.Application.Canjes.Dtos;
using LaCeleste.Application.Common;
using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;
using LaCeleste.Tests.Infraestructura;

namespace LaCeleste.Tests.Aplicacion;

public sealed class CanjesServiceTests
{
    [Fact]
    public async Task Canje_exitoso_descuenta_saldo_y_stock_y_registra_el_movimiento()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 500);
        var premio = escenario.AgregarPremio(costoPuntos: 100, stock: 3);
        var servicio = escenario.CrearServicioDeCanjes();

        var resultado = await servicio.CanjearAsync(cliente.Id, new CanjearRequest(premio.Id, "clave-1"));

        Assert.True(resultado.IsSuccess);
        var respuesta = Assert.IsType<CanjearResponse>(resultado.Value);
        Assert.False(respuesta.Repetido);
        Assert.Equal(400, respuesta.SaldoPuntos);
        Assert.Equal("Pendiente", respuesta.Estado);

        Assert.Equal(400, escenario.Persistencia.ClienteGuardado(cliente.Id)!.SaldoPuntos);
        Assert.Equal(2, escenario.Persistencia.PremioGuardado(premio.Id)!.Stock);

        var movimiento = Assert.Single(escenario.Persistencia.Movimientos);
        Assert.Equal(TipoMovimiento.Debito, movimiento.Tipo);
        Assert.Equal(100, movimiento.Cantidad);
        Assert.Equal($"canje:{respuesta.Id}", movimiento.ReferenciaOperacion);

        var canjeGuardado = Assert.Single(escenario.Persistencia.Canjes);
        Assert.Equal(respuesta.Id, canjeGuardado.Id);
        Assert.Equal(cliente.Id, canjeGuardado.ClienteId);
        Assert.Equal(1, escenario.UnitOfWork.Guardados);
    }

    [Fact]
    public async Task La_misma_idempotency_key_devuelve_el_canje_existente_sin_volver_a_debitar()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 500);
        var premio = escenario.AgregarPremio(costoPuntos: 100, stock: 3);
        var servicio = escenario.CrearServicioDeCanjes();
        var request = new CanjearRequest(premio.Id, "clave-repetida");

        var primera = await servicio.CanjearAsync(cliente.Id, request);
        var segunda = await servicio.CanjearAsync(cliente.Id, request);

        Assert.True(primera.IsSuccess);
        Assert.True(segunda.IsSuccess);
        Assert.True(segunda.Value!.Repetido);
        Assert.Equal(primera.Value!.Id, segunda.Value!.Id);
        Assert.Equal(400, segunda.Value.SaldoPuntos);

        Assert.Equal(400, escenario.Persistencia.ClienteGuardado(cliente.Id)!.SaldoPuntos);
        Assert.Equal(2, escenario.Persistencia.PremioGuardado(premio.Id)!.Stock);
        Assert.Single(escenario.Persistencia.Movimientos);
        Assert.Single(escenario.Persistencia.Canjes);
        Assert.Equal(1, escenario.UnitOfWork.Guardados);
    }

    [Fact]
    public async Task Sin_stock_devuelve_sin_stock_sin_modificar_el_saldo()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 500);
        var premio = escenario.AgregarPremio(costoPuntos: 100, stock: 0);
        var servicio = escenario.CrearServicioDeCanjes();

        var resultado = await servicio.CanjearAsync(cliente.Id, new CanjearRequest(premio.Id, "clave-sin-stock"));

        Assert.False(resultado.IsSuccess);
        Assert.Equal("sin_stock", resultado.ErrorCode);
        Assert.Equal(500, escenario.Persistencia.ClienteGuardado(cliente.Id)!.SaldoPuntos);
        Assert.Empty(escenario.Persistencia.Movimientos);
        Assert.Empty(escenario.Persistencia.Canjes);
    }

    [Fact]
    public async Task Saldo_insuficiente_devuelve_saldo_insuficiente()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 50);
        var premio = escenario.AgregarPremio(costoPuntos: 100, stock: 3);
        var servicio = escenario.CrearServicioDeCanjes();

        var resultado = await servicio.CanjearAsync(cliente.Id, new CanjearRequest(premio.Id, "clave-saldo"));

        Assert.False(resultado.IsSuccess);
        Assert.Equal("saldo_insuficiente", resultado.ErrorCode);
        Assert.Equal(50, escenario.Persistencia.ClienteGuardado(cliente.Id)!.SaldoPuntos);
        Assert.Equal(3, escenario.Persistencia.PremioGuardado(premio.Id)!.Stock);
    }

    [Fact]
    public async Task Premio_inactivo_devuelve_premio_inactivo()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 500);
        var premio = escenario.AgregarPremio(costoPuntos: 100, stock: 3, activo: false);
        var servicio = escenario.CrearServicioDeCanjes();

        var resultado = await servicio.CanjearAsync(cliente.Id, new CanjearRequest(premio.Id, "clave-inactivo"));

        Assert.False(resultado.IsSuccess);
        Assert.Equal("premio_inactivo", resultado.ErrorCode);
        Assert.Empty(escenario.Persistencia.Movimientos);
    }

    [Fact]
    public async Task Un_conflicto_en_el_primer_intento_reintenta_con_el_estado_persistido()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 500);
        var premio = escenario.AgregarPremio(costoPuntos: 100, stock: 3);
        var servicio = escenario.CrearServicioDeCanjes();
        escenario.UnitOfWork.EfectosAlGuardar.Enqueue(() => throw new ConflictoConcurrenciaException());

        var resultado = await servicio.CanjearAsync(cliente.Id, new CanjearRequest(premio.Id, "clave-reintento"));

        Assert.True(resultado.IsSuccess);
        Assert.False(resultado.Value!.Repetido);
        Assert.Equal(new[] { 500, 500 }, escenario.Clientes.SaldosEntregados);
        Assert.Equal(new[] { 3, 3 }, escenario.Premios.StocksEntregados);
        Assert.Equal(400, escenario.Persistencia.ClienteGuardado(cliente.Id)!.SaldoPuntos);
        Assert.Equal(2, escenario.Persistencia.PremioGuardado(premio.Id)!.Stock);
        Assert.Single(escenario.Persistencia.Movimientos);
        Assert.Single(escenario.Persistencia.Canjes);
        Assert.Equal(2, escenario.UnitOfWork.IntentosDeGuardado);
        Assert.Equal(1, escenario.UnitOfWork.Guardados);
    }

    [Fact]
    public async Task Tres_conflictos_devuelven_conflicto_concurrencia_sin_persistir_nada()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 500);
        var premio = escenario.AgregarPremio(costoPuntos: 100, stock: 3);
        var servicio = escenario.CrearServicioDeCanjes();

        for (var intento = 0; intento < 3; intento++)
        {
            escenario.UnitOfWork.EfectosAlGuardar.Enqueue(() => throw new ConflictoConcurrenciaException());
        }

        var resultado = await servicio.CanjearAsync(cliente.Id, new CanjearRequest(premio.Id, "clave-conflicto"));

        Assert.False(resultado.IsSuccess);
        Assert.Equal("conflicto_concurrencia", resultado.ErrorCode);
        Assert.Equal(new[] { 500, 500, 500 }, escenario.Clientes.SaldosEntregados);
        Assert.Equal(500, escenario.Persistencia.ClienteGuardado(cliente.Id)!.SaldoPuntos);
        Assert.Equal(3, escenario.Persistencia.PremioGuardado(premio.Id)!.Stock);
        Assert.Empty(escenario.Persistencia.Movimientos);
        Assert.Empty(escenario.Persistencia.Canjes);
        Assert.Equal(3, escenario.UnitOfWork.IntentosDeGuardado);
        Assert.Equal(0, escenario.UnitOfWork.Guardados);
    }

    [Fact]
    public async Task Un_registro_duplicado_devuelve_el_canje_que_ya_existe()
    {
        var escenario = new Escenario();
        var cliente = escenario.AgregarCliente(saldoPuntos: 500);
        var premio = escenario.AgregarPremio(costoPuntos: 100, stock: 3);
        var servicio = escenario.CrearServicioDeCanjes();
        var clave = "clave-duplicada";
        var canjeExistente = Canje.Crear(cliente.Id, premio.Id, 100, clave, escenario.Ahora.UtcDateTime);

        escenario.UnitOfWork.EfectosAlGuardar.Enqueue(() =>
        {
            escenario.Persistencia.SembrarCanje(canjeExistente);
            throw new RegistroDuplicadoException();
        });

        var resultado = await servicio.CanjearAsync(cliente.Id, new CanjearRequest(premio.Id, clave));

        Assert.True(resultado.IsSuccess);
        Assert.True(resultado.Value!.Repetido);
        Assert.Equal(canjeExistente.Id, resultado.Value!.Id);
        Assert.Equal(500, escenario.Persistencia.ClienteGuardado(cliente.Id)!.SaldoPuntos);
        Assert.Equal(3, escenario.Persistencia.PremioGuardado(premio.Id)!.Stock);
        Assert.Empty(escenario.Persistencia.Movimientos);
        Assert.Equal(canjeExistente.Id, Assert.Single(escenario.Persistencia.Canjes).Id);
    }
}
