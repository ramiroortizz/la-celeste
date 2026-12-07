using System.Net.Mail;
using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Abstractions.Security;
using LaCeleste.Application.Auth.Dtos;
using LaCeleste.Application.Common;
using LaCeleste.Domain.Entities;

namespace LaCeleste.Application.Auth;

public sealed class AuthService : IAuthService
{
    private const int LargoMaximoNombre = 100;
    private const int LargoMaximoEmail = 320;
    private const int LargoMinimoPassword = 8;
    private const int LargoMaximoPassword = 128;

    private readonly IClienteRepository _clientes;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _tokenGenerator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public AuthService(
        IClienteRepository clientes,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator tokenGenerator,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _clientes = clientes;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<RegistroResponse>> RegistrarAsync(
        RegistroRequest request,
        CancellationToken cancellationToken = default)
    {
        var errores = ValidarRegistro(request);

        if (errores.Count > 0)
        {
            return Result<RegistroResponse>.Invalid(errores);
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _clientes.ExisteEmailAsync(email, cancellationToken))
        {
            return Result<RegistroResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["email"] = ["Ya existe una cuenta registrada con ese correo."]
            });
        }

        var cliente = Cliente.Crear(
            request.Nombre,
            request.Apellido,
            email,
            _passwordHasher.Hash(request.Password),
            _timeProvider.GetUtcNow().UtcDateTime);

        _clientes.Agregar(cliente);

        try
        {
            await _unitOfWork.GuardarCambiosAsync(cancellationToken);
        }
        catch (RegistroDuplicadoException)
        {
            return Result<RegistroResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["email"] = ["Ya existe una cuenta registrada con ese correo."]
            });
        }

        return Result<RegistroResponse>.Success(new RegistroResponse(cliente.Id, cliente.Email));
    }

    public async Task<Result<LoginResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Result<LoginResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["credenciales"] = ["El correo y la contraseña son obligatorios."]
            });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var cliente = await _clientes.ObtenerPorEmailAsync(email, cancellationToken);

        if (cliente is null || !_passwordHasher.Verify(request.Password, cliente.PasswordHash))
        {
            return Result<LoginResponse>.Failure("credenciales_invalidas");
        }

        if (!cliente.Activo)
        {
            return Result<LoginResponse>.Failure("cuenta_inactiva");
        }

        var token = _tokenGenerator.Generar(cliente);

        return Result<LoginResponse>.Success(new LoginResponse(
            token.Valor,
            token.ExpiraUtc,
            cliente.Id,
            cliente.Nombre,
            cliente.Apellido,
            cliente.Email,
            cliente.SaldoPuntos,
            cliente.Rol.ToString()));
    }

    private static Dictionary<string, string[]> ValidarRegistro(RegistroRequest request)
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
        else if (request.Apellido.Trim().Length > LargoMaximoNombre)
        {
            errores["apellido"] = [$"El apellido no puede superar los {LargoMaximoNombre} caracteres."];
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            errores["email"] = ["El correo es obligatorio."];
        }
        else if (request.Email.Trim().Length > LargoMaximoEmail)
        {
            errores["email"] = [$"El correo no puede superar los {LargoMaximoEmail} caracteres."];
        }
        else if (!EsEmailValido(request.Email))
        {
            errores["email"] = ["El correo no tiene un formato válido."];
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            errores["password"] = ["La contraseña es obligatoria."];
        }
        else if (request.Password.Length < LargoMinimoPassword)
        {
            errores["password"] = [$"La contraseña debe tener al menos {LargoMinimoPassword} caracteres."];
        }
        else if (request.Password.Length > LargoMaximoPassword)
        {
            errores["password"] = [$"La contraseña no puede superar los {LargoMaximoPassword} caracteres."];
        }

        return errores;
    }

    private static bool EsEmailValido(string email)
    {
        var valor = email.Trim();

        if (!valor.Contains('@'))
        {
            return false;
        }

        try
        {
            var direccion = new MailAddress(valor);
            return string.Equals(direccion.Address, valor, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            return false;
        }
    }
}