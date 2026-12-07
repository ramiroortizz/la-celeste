using LaCeleste.Application.Auth.Dtos;
using LaCeleste.Application.Common;

namespace LaCeleste.Application.Auth;

public interface IAuthService
{
    Task<Result<RegistroResponse>> RegistrarAsync(
        RegistroRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<LoginResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);
}