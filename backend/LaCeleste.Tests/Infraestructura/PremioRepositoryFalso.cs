using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Domain.Entities;

namespace LaCeleste.Tests.Infraestructura;

internal sealed class PremioRepositoryFalso : IPremioRepository
{
    private readonly PersistenciaEnMemoria _persistencia;

    public PremioRepositoryFalso(PersistenciaEnMemoria persistencia) => _persistencia = persistencia;

    public List<int> StocksEntregados { get; } = [];

    public Task<Premio?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_persistencia.TryObtenerPremio(id, out var almacenado))
        {
            return Task.FromResult<Premio?>(null);
        }

        var premio = ClonadorDeEntidades.Clonar(almacenado!);
        StocksEntregados.Add(premio.Stock);
        _persistencia.Rastrear(() => _persistencia.GuardarPremio(premio));
        return Task.FromResult<Premio?>(premio);
    }

    public Task<IReadOnlyList<Premio>> ListarActivosAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Premio>>(
            _persistencia.Premios.Where(p => p.Activo).Select(ClonadorDeEntidades.Clonar).ToList());

    public void Agregar(Premio premio) =>
        _persistencia.ProgramarAlta(() => _persistencia.GuardarPremio(premio));
}
