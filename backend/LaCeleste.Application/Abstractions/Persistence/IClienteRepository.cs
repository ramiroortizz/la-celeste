using LaCeleste.Domain.Entities;

namespace LaCeleste.Application.Abstractions.Persistence;

public interface IClienteRepository
{
    Task<Cliente?> ObtenerPorEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<Cliente?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExisteEmailAsync(string email, CancellationToken cancellationToken = default);

    void Agregar(Cliente cliente);

    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);

    void DescartarCambios();
}
