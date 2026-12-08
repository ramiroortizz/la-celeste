using LaCeleste.Application.Common;
using LaCeleste.Application.Perfil.Dtos;

namespace LaCeleste.Application.Perfil;

public interface IPerfilService
{
    Task<Result<PerfilResponse>> ObtenerAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);

    Task<Result<PerfilResponse>> ActualizarAsync(
        Guid clienteId,
        ActualizarPerfilRequest request,
        CancellationToken cancellationToken = default);
}