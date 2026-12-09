using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Domain.Entities;

namespace LaCeleste.Tests.Infraestructura;

internal sealed class ClienteRepositoryFalso : IClienteRepository
{
    private readonly PersistenciaEnMemoria _persistencia;

    public ClienteRepositoryFalso(PersistenciaEnMemoria persistencia) => _persistencia = persistencia;

    public List<int> SaldosEntregados { get; } = [];

    public Task<Cliente?> ObtenerPorEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizado = email.Trim().ToLowerInvariant();
        var almacenado = _persistencia.Clientes.FirstOrDefault(c => c.Email == normalizado);

        return Task.FromResult(Materializar(almacenado));
    }

    public Task<Cliente?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_persistencia.TryObtenerCliente(id, out var almacenado))
        {
            return Task.FromResult<Cliente?>(null);
        }

        var cliente = Materializar(almacenado!);
        SaldosEntregados.Add(cliente!.SaldoPuntos);
        return Task.FromResult<Cliente?>(cliente);
    }

    public Task<bool> ExisteEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizado = email.Trim().ToLowerInvariant();
        return Task.FromResult(_persistencia.Clientes.Any(c => c.Email == normalizado));
    }

    public void Agregar(Cliente cliente) =>
        _persistencia.ProgramarAlta(() => _persistencia.GuardarCliente(cliente));

    private Cliente? Materializar(Cliente? almacenado)
    {
        if (almacenado is null)
        {
            return null;
        }

        var cliente = ClonadorDeEntidades.Clonar(almacenado);
        _persistencia.Rastrear(() => _persistencia.GuardarCliente(cliente));
        return cliente;
    }
}
