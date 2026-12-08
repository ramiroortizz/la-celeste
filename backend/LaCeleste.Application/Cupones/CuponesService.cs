using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Common;
using LaCeleste.Application.Cupones.Dtos;
using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;

namespace LaCeleste.Application.Cupones;

public sealed class CuponesService : ICuponesService
{
    private const int LargoMaximoNombre = 150;
    private const int LargoMaximoDescripcion = 500;
    private const int LargoMaximoCodigo = 50;

    private readonly ICuponRepository _cupones;
    private readonly IClienteRepository _clientes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CuponesService(
        ICuponRepository cupones,
        IClienteRepository clientes,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _cupones = cupones;
        _clientes = clientes;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<CuponResponse>> CrearCuponAsync(
        CrearCuponRequest request,
        CancellationToken cancellationToken = default)
    {
        var errores = ValidarCreacion(request);

        if (errores.Count > 0)
        {
            return Result<CuponResponse>.Invalid(errores);
        }

        var cupon = Cupon.Crear(
            request.Nombre,
            request.Descripcion,
            request.Codigo,
            NormalizarUtc(request.FechaInicioUtc),
            NormalizarUtc(request.FechaVencimientoUtc));

        _cupones.AgregarCupon(cupon);

        try
        {
            await _unitOfWork.GuardarCambiosAsync(cancellationToken);
        }
        catch (RegistroDuplicadoException)
        {
            _unitOfWork.DescartarCambios();
            return Result<CuponResponse>.Failure("codigo_duplicado");
        }

        return Result<CuponResponse>.Success(Mapear(cupon));
    }

    public async Task<Result<IReadOnlyList<CuponResponse>>> ListarCuponesAsync(
        CancellationToken cancellationToken = default)
    {
        var cupones = await _cupones.ListarAsync(cancellationToken);

        return Result<IReadOnlyList<CuponResponse>>.Success(cupones.Select(Mapear).ToList());
    }

    public async Task<Result<AsignarCuponResponse>> AsignarAsync(
        Guid cuponId,
        AsignarCuponRequest request,
        CancellationToken cancellationToken = default)
    {
        if (cuponId == Guid.Empty)
        {
            return Result<AsignarCuponResponse>.Failure("cupon_no_encontrado");
        }

        if (request.ClienteId == Guid.Empty)
        {
            return Result<AsignarCuponResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["clienteId"] = ["El cliente es obligatorio."]
            });
        }

        var cupon = await _cupones.ObtenerPorIdAsync(cuponId, cancellationToken);

        if (cupon is null)
        {
            return Result<AsignarCuponResponse>.Failure("cupon_no_encontrado");
        }

        var cliente = await _clientes.ObtenerPorIdAsync(request.ClienteId, cancellationToken);

        if (cliente is null)
        {
            return Result<AsignarCuponResponse>.Failure("cliente_no_encontrado");
        }

        var ahora = _timeProvider.GetUtcNow().UtcDateTime;

        if (!cupon.EstaVigente(ahora))
        {
            return Result<AsignarCuponResponse>.Failure("cupon_no_vigente");
        }

        var existente = await _cupones.ObtenerAsignacionAsync(request.ClienteId, cuponId, cancellationToken);

        if (existente is not null)
        {
            return Result<AsignarCuponResponse>.Failure("cupon_ya_asignado");
        }

        var asignacion = ClienteCupon.Asignar(request.ClienteId, cuponId, ahora);

        _cupones.AgregarAsignacion(asignacion);

        try
        {
            await _unitOfWork.GuardarCambiosAsync(cancellationToken);
        }
        catch (RegistroDuplicadoException)
        {
            _unitOfWork.DescartarCambios();
            return Result<AsignarCuponResponse>.Failure("cupon_ya_asignado");
        }

        return Result<AsignarCuponResponse>.Success(new AsignarCuponResponse(
            asignacion.Id,
            asignacion.ClienteId,
            asignacion.CuponId,
            asignacion.Estado.ToString(),
            asignacion.FechaAsignacionUtc));
    }

    public async Task<Result<IReadOnlyList<MiCuponResponse>>> ListarMisCuponesAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default)
    {
        if (clienteId == Guid.Empty)
        {
            return Result<IReadOnlyList<MiCuponResponse>>.Failure("cliente_no_encontrado");
        }

        var ahora = _timeProvider.GetUtcNow().UtcDateTime;
        var cupones = await _cupones.ListarAsignadosAsync(clienteId, cancellationToken);

        return Result<IReadOnlyList<MiCuponResponse>>.Success(
            cupones.Select(cupon => Mapear(cupon, ahora)).ToList());
    }

    public async Task<Result<MiCuponResponse>> UsarAsync(
        Guid clienteId,
        Guid clienteCuponId,
        CancellationToken cancellationToken = default)
    {
        if (clienteCuponId == Guid.Empty)
        {
            return Result<MiCuponResponse>.Failure("cupon_no_encontrado");
        }

        var asignacion = await _cupones.ObtenerAsignacionDeClienteAsync(
            clienteCuponId,
            clienteId,
            cancellationToken);

        if (asignacion is null)
        {
            return Result<MiCuponResponse>.Failure("cupon_no_encontrado");
        }

        if (asignacion.Estado != EstadoCuponCliente.Disponible)
        {
            return Result<MiCuponResponse>.Failure("cupon_no_disponible");
        }

        var cupon = await _cupones.ObtenerPorIdAsync(asignacion.CuponId, cancellationToken);

        if (cupon is null)
        {
            return Result<MiCuponResponse>.Failure("cupon_no_encontrado");
        }

        var ahora = _timeProvider.GetUtcNow().UtcDateTime;
        var vencido = !cupon.EstaVigente(ahora);

        try
        {
            if (vencido)
            {
                asignacion.MarcarVencido();
            }
            else
            {
                asignacion.MarcarUsado(ahora);
            }

            await _unitOfWork.GuardarCambiosAsync(cancellationToken);
        }
        catch (ConflictoConcurrenciaException)
        {
            _unitOfWork.DescartarCambios();
            return Result<MiCuponResponse>.Failure("conflicto_concurrencia");
        }

        if (vencido)
        {
            return Result<MiCuponResponse>.Failure("cupon_vencido");
        }

        return Result<MiCuponResponse>.Success(new MiCuponResponse(
            asignacion.Id,
            cupon.Nombre,
            cupon.Descripcion,
            cupon.Codigo,
            asignacion.Estado.ToString(),
            asignacion.FechaAsignacionUtc,
            cupon.FechaVencimientoUtc,
            asignacion.FechaUsoUtc));
    }

    private static MiCuponResponse Mapear(CuponAsignadoDetalle detalle, DateTime ahora)
    {
        var estado = detalle.Estado == EstadoCuponCliente.Disponible &&
                     (!detalle.CuponActivo || ahora > detalle.FechaVencimientoUtc)
            ? EstadoCuponCliente.Vencido
            : detalle.Estado;

        return new MiCuponResponse(
            detalle.Id,
            detalle.Nombre,
            detalle.Descripcion,
            detalle.Codigo,
            estado.ToString(),
            detalle.FechaAsignacionUtc,
            detalle.FechaVencimientoUtc,
            detalle.FechaUsoUtc);
    }

    private static CuponResponse Mapear(Cupon cupon) =>
        new(
            cupon.Id,
            cupon.Nombre,
            cupon.Descripcion,
            cupon.Codigo,
            cupon.FechaInicioUtc,
            cupon.FechaVencimientoUtc,
            cupon.Activo);

    private static Dictionary<string, string[]> ValidarCreacion(CrearCuponRequest request)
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

        if (string.IsNullOrWhiteSpace(request.Descripcion))
        {
            errores["descripcion"] = ["La descripción es obligatoria."];
        }
        else if (request.Descripcion.Trim().Length > LargoMaximoDescripcion)
        {
            errores["descripcion"] =
                [$"La descripción no puede superar los {LargoMaximoDescripcion} caracteres."];
        }

        if (string.IsNullOrWhiteSpace(request.Codigo))
        {
            errores["codigo"] = ["El código es obligatorio."];
        }
        else if (request.Codigo.Trim().Length > LargoMaximoCodigo)
        {
            errores["codigo"] = [$"El código no puede superar los {LargoMaximoCodigo} caracteres."];
        }

        if (request.FechaVencimientoUtc <= request.FechaInicioUtc)
        {
            errores["fechaVencimientoUtc"] = ["El vencimiento debe ser posterior al inicio."];
        }

        return errores;
    }

    private static DateTime NormalizarUtc(DateTime valor) =>
        valor.Kind == DateTimeKind.Utc ? valor : DateTime.SpecifyKind(valor, DateTimeKind.Utc);
}