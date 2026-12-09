using LaCeleste.Application.Canjes;
using LaCeleste.Application.Cupones;
using LaCeleste.Application.Puntos;
using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;

namespace LaCeleste.Tests.Infraestructura;

internal sealed class Escenario
{
    private static readonly DateTimeOffset AhoraPorDefecto = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    private int _clientesCreados;
    private int _premiosCreados;
    private int _cuponesCreados;

    public Escenario(DateTimeOffset? ahora = null)
    {
        Ahora = ahora ?? AhoraPorDefecto;
        Persistencia = new PersistenciaEnMemoria();
        Clientes = new ClienteRepositoryFalso(Persistencia);
        Premios = new PremioRepositoryFalso(Persistencia);
        Canjes = new CanjeRepositoryFalso(Persistencia);
        Movimientos = new MovimientoPuntosRepositoryFalso(Persistencia);
        Cupones = new CuponRepositoryFalso(Persistencia);
        UnitOfWork = new UnitOfWorkFalso(Persistencia);
        Reloj = new RelojFijo(Ahora);
    }

    public DateTimeOffset Ahora { get; }

    public PersistenciaEnMemoria Persistencia { get; }

    public ClienteRepositoryFalso Clientes { get; }

    public PremioRepositoryFalso Premios { get; }

    public CanjeRepositoryFalso Canjes { get; }

    public MovimientoPuntosRepositoryFalso Movimientos { get; }

    public CuponRepositoryFalso Cupones { get; }

    public UnitOfWorkFalso UnitOfWork { get; }

    public RelojFijo Reloj { get; }

    public CanjesService CrearServicioDeCanjes() =>
        new(Canjes, Clientes, Premios, Movimientos, UnitOfWork, Reloj);

    public PuntosService CrearServicioDePuntos() =>
        new(Clientes, Movimientos, UnitOfWork, Reloj);

    public CuponesService CrearServicioDeCupones() =>
        new(Cupones, Clientes, UnitOfWork, Reloj);

    public Cliente AgregarCliente(int saldoPuntos = 0, bool activo = true)
    {
        var numero = ++_clientesCreados;
        var cliente = Cliente.Crear(
            $"Cliente {numero}",
            "Perez",
            $"cliente{numero}@correo.com",
            "hash-de-prueba",
            Ahora.UtcDateTime);

        if (saldoPuntos > 0)
        {
            cliente.AcreditarPuntos(saldoPuntos);
        }

        if (!activo)
        {
            cliente.Desactivar();
        }

        Persistencia.SembrarCliente(cliente);
        return cliente;
    }

    public Premio AgregarPremio(int costoPuntos = 100, int stock = 1, bool activo = true)
    {
        var numero = ++_premiosCreados;
        var premio = Premio.Crear($"Premio {numero}", "Premio de prueba", costoPuntos, stock);

        if (!activo)
        {
            premio.Desactivar();
        }

        Persistencia.SembrarPremio(premio);
        return premio;
    }

    public Cupon AgregarCupon(DateTime fechaInicioUtc, DateTime fechaVencimientoUtc)
    {
        var numero = ++_cuponesCreados;
        var cupon = Cupon.Crear(
            $"Cupon {numero}",
            "Cupon de prueba",
            $"CUPON{numero}",
            fechaInicioUtc,
            fechaVencimientoUtc);

        Persistencia.SembrarCupon(cupon);
        return cupon;
    }

    public ClienteCupon AgregarAsignacion(Guid clienteId, Guid cuponId)
    {
        var asignacion = ClienteCupon.Asignar(clienteId, cuponId, Ahora.UtcDateTime);
        Persistencia.SembrarAsignacion(asignacion);
        return asignacion;
    }

    public MovimientoPuntos AgregarMovimiento(
        Guid clienteId,
        TipoMovimiento tipo,
        int cantidad,
        DateTime fechaCreacionUtc)
    {
        var movimiento = MovimientoPuntos.Crear(
            clienteId,
            tipo,
            cantidad,
            "Movimiento de prueba",
            null,
            fechaCreacionUtc);

        Persistencia.SembrarMovimiento(movimiento);
        return movimiento;
    }
}
