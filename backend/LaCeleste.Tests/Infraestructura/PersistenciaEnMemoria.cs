using LaCeleste.Domain.Entities;

namespace LaCeleste.Tests.Infraestructura;

// Emula el contexto de EF Core: el estado persistido solo cambia al confirmar,
// y cada lectura entrega una copia materializada distinta de la almacenada.
internal sealed class PersistenciaEnMemoria
{
    private readonly Dictionary<Guid, Cliente> _clientes = [];
    private readonly Dictionary<Guid, Premio> _premios = [];
    private readonly Dictionary<Guid, Canje> _canjes = [];
    private readonly Dictionary<Guid, MovimientoPuntos> _movimientos = [];
    private readonly Dictionary<Guid, Cupon> _cupones = [];
    private readonly Dictionary<Guid, ClienteCupon> _asignaciones = [];

    private readonly List<Action> _altasPendientes = [];
    private readonly List<Action> _cambiosPendientes = [];

    internal IReadOnlyList<Cliente> Clientes => _clientes.Values.ToList();

    internal IReadOnlyList<Premio> Premios => _premios.Values.ToList();

    internal IReadOnlyList<Canje> Canjes => _canjes.Values.ToList();

    internal IReadOnlyList<MovimientoPuntos> Movimientos => _movimientos.Values.ToList();

    internal IReadOnlyList<Cupon> Cupones => _cupones.Values.ToList();

    internal IReadOnlyList<ClienteCupon> Asignaciones => _asignaciones.Values.ToList();

    internal void Rastrear(Action cambio) => _cambiosPendientes.Add(cambio);

    internal void ProgramarAlta(Action alta) => _altasPendientes.Add(alta);

    internal int Confirmar()
    {
        foreach (var alta in _altasPendientes)
        {
            alta();
        }

        foreach (var cambio in _cambiosPendientes)
        {
            cambio();
        }

        var confirmados = _altasPendientes.Count + _cambiosPendientes.Count;
        LimpiarRastro();
        return confirmados;
    }

    internal void Descartar() => LimpiarRastro();

    internal void SembrarCliente(Cliente cliente) => GuardarCliente(cliente);

    internal void SembrarPremio(Premio premio) => GuardarPremio(premio);

    internal void SembrarCanje(Canje canje) => GuardarCanje(canje);

    internal void SembrarMovimiento(MovimientoPuntos movimiento) => GuardarMovimiento(movimiento);

    internal void SembrarCupon(Cupon cupon) => GuardarCupon(cupon);

    internal void SembrarAsignacion(ClienteCupon asignacion) => GuardarAsignacion(asignacion);

    internal bool TryObtenerCliente(Guid id, out Cliente? cliente) => _clientes.TryGetValue(id, out cliente);

    internal bool TryObtenerPremio(Guid id, out Premio? premio) => _premios.TryGetValue(id, out premio);

    internal bool TryObtenerCanje(Guid id, out Canje? canje) => _canjes.TryGetValue(id, out canje);

    internal bool TryObtenerCupon(Guid id, out Cupon? cupon) => _cupones.TryGetValue(id, out cupon);

    internal bool TryObtenerAsignacion(Guid id, out ClienteCupon? asignacion) =>
        _asignaciones.TryGetValue(id, out asignacion);

    internal void GuardarCliente(Cliente cliente) => _clientes[cliente.Id] = ClonadorDeEntidades.Clonar(cliente);

    internal void GuardarPremio(Premio premio) => _premios[premio.Id] = ClonadorDeEntidades.Clonar(premio);

    internal void GuardarCanje(Canje canje) => _canjes[canje.Id] = ClonadorDeEntidades.Clonar(canje);

    internal void GuardarMovimiento(MovimientoPuntos movimiento) =>
        _movimientos[movimiento.Id] = ClonadorDeEntidades.Clonar(movimiento);

    internal void GuardarCupon(Cupon cupon) => _cupones[cupon.Id] = ClonadorDeEntidades.Clonar(cupon);

    internal void GuardarAsignacion(ClienteCupon asignacion) =>
        _asignaciones[asignacion.Id] = ClonadorDeEntidades.Clonar(asignacion);

    internal Cliente? ClienteGuardado(Guid id) =>
        _clientes.TryGetValue(id, out var cliente) ? ClonadorDeEntidades.Clonar(cliente) : null;

    internal Premio? PremioGuardado(Guid id) =>
        _premios.TryGetValue(id, out var premio) ? ClonadorDeEntidades.Clonar(premio) : null;

    internal ClienteCupon? AsignacionGuardada(Guid id) =>
        _asignaciones.TryGetValue(id, out var asignacion) ? ClonadorDeEntidades.Clonar(asignacion) : null;

    private void LimpiarRastro()
    {
        _altasPendientes.Clear();
        _cambiosPendientes.Clear();
    }
}
