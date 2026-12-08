using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Common;
using LaCeleste.Application.Perfil.Dtos;
using LaCeleste.Domain.Entities;

namespace LaCeleste.Application.Perfil;

public sealed class PerfilService : IPerfilService
{
    private const int LargoMaximoNombre = 100;
    private const int LargoMaximoApellido = 100;

    private readonly IClienteRepository _clientes;
    private readonly IUnitOfWork _unitOfWork;

    public PerfilService(IClienteRepository clientes, IUnitOfWork unitOfWork)
    {
        _clientes = clientes;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PerfilResponse>> ObtenerAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default)
    {
        var cliente = await _clientes.ObtenerPorIdAsync(clienteId, cancellationToken);

        return cliente is null
            ? Result<PerfilResponse>.Failure("cliente_no_encontrado")
            : Result<PerfilResponse>.Success(Mapear(cliente));
    }

    public async Task<Result<PerfilResponse>> ActualizarAsync(
        Guid clienteId,
        ActualizarPerfilRequest request,
        CancellationToken cancellationToken = default)
    {
        var errores = Validar(request);

        if (errores.Count > 0)
        {
            return Result<PerfilResponse>.Invalid(errores);
        }

        var cliente = await _clientes.ObtenerPorIdAsync(clienteId, cancellationToken);

        if (cliente is null)
        {
            return Result<PerfilResponse>.Failure("cliente_no_encontrado");
        }

        try
        {
            cliente.ActualizarPerfil(request.Nombre, request.Apellido);
            await _unitOfWork.GuardarCambiosAsync(cancellationToken);
        }
        catch (ConflictoConcurrenciaException)
        {
            _unitOfWork.DescartarCambios();
            return Result<PerfilResponse>.Failure("conflicto_concurrencia");
        }

        return Result<PerfilResponse>.Success(Mapear(cliente));
    }

    private static PerfilResponse Mapear(Cliente cliente) =>
        new(
            cliente.Id,
            cliente.Nombre,
            cliente.Apellido,
            cliente.Email,
            cliente.SaldoPuntos,
            cliente.Rol.ToString(),
            cliente.Activo,
            cliente.FechaRegistroUtc);

    private static Dictionary<string, string[]> Validar(ActualizarPerfilRequest request)
    {
        var errores = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Nombre))
        {
            errores["nombre"] = ["El nombre es obligatorio."];
        }
        else if (request.Nombre.Trim().Length > LargoMaximoNombre)
        {
            errores["nombre"] = [$"El nombre no puede superar los {LargoMaximoNombre} caracteres."];
        }

        if (string.IsNullOrWhiteSpace(request.Apellido))
        {
            errores["apellido"] = ["El apellido es obligatorio."];
        }
        else if (request.Apellido.Trim().Length > LargoMaximoApellido)
        {
            errores["apellido"] = [$"El apellido no puede superar los {LargoMaximoApellido} caracteres."];
        }

        return errores;
    }
}