using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Common;
using LaCeleste.Application.Puntos.Dtos;
using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;

namespace LaCeleste.Application.Puntos;

public sealed class PuntosService : IPuntosService
{
    private const int MaxIntentos = 3;
    private const int LargoMaximoDescripcion = 200;
    private const int LargoMaximoReferencia = 100;
    private const int TamanoMaximoPagina = 100;

    private readonly IClienteRepository _clientes;
    private readonly IMovimientoPuntosRepository _movimientos;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public PuntosService(
        IClienteRepository clientes,
        IMovimientoPuntosRepository movimientos,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _clientes = clientes;
        _movimientos = movimientos;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<OperacionPuntosResponse>> AcreditarAsync(
        RegistrarMovimientoRequest request,
        CancellationToken cancellationToken = default)
    {
        var errores = Validar(request);

        if (errores.Count > 0)
        {
            return Result<OperacionPuntosResponse>.Invalid(errores);
        }

        var referencia = Normalizar(request.ReferenciaOperacion);

        if (referencia is not null && await _movimientos.ExisteReferenciaAsync(referencia, cancellationToken))
        {
            return Result<OperacionPuntosResponse>.Failure("referencia_duplicada");
        }

        return await RegistrarAsync(
            request,
            TipoMovimiento.Credito,
            referencia,
            cliente =>
            {
                cliente.AcreditarPuntos(request.Cantidad);
                return null;
            },
            cancellationToken);
    }

    public async Task<Result<OperacionPuntosResponse>> DebitarAsync(
        RegistrarMovimientoRequest request,
        CancellationToken cancellationToken = default)
    {
        var errores = Validar(request);

        if (errores.Count > 0)
        {
            return Result<OperacionPuntosResponse>.Invalid(errores);
        }

        var referencia = Normalizar(request.ReferenciaOperacion);

        if (referencia is not null && await _movimientos.ExisteReferenciaAsync(referencia, cancellationToken))
        {
            return Result<OperacionPuntosResponse>.Failure("referencia_duplicada");
        }

        return await RegistrarAsync(
            request,
            TipoMovimiento.Debito,
            referencia,
            cliente =>
            {
                if (cliente.SaldoPuntos < request.Cantidad)
                {
                    return "saldo_insuficiente";
                }

                cliente.DebitarPuntos(request.Cantidad);
                return null;
            },
            cancellationToken);
    }

    public async Task<Result<HistorialResponse>> HistorialAsync(
        Guid clienteId,
        int pagina,
        int tamano,
        CancellationToken cancellationToken = default)
    {
        var errores = new Dictionary<string, string[]>();

        if (pagina < 1)
        {
            errores["pagina"] = ["La página debe ser mayor o igual a 1."];
        }

        if (tamano < 1 || tamano > TamanoMaximoPagina)
        {
            errores["tamano"] = [$"El tamaño debe estar entre 1 y {TamanoMaximoPagina}."];
        }

        if (errores.Count > 0)
        {
            return Result<HistorialResponse>.Invalid(errores);
        }

        var total = await _movimientos.ContarAsync(clienteId, cancellationToken);

        var movimientos = await _movimientos.ListarAsync(
            clienteId,
            (pagina - 1) * tamano,
            tamano,
            cancellationToken);

        return Result<HistorialResponse>.Success(new HistorialResponse(
            pagina,
            tamano,
            total,
            movimientos.Select(Mapear).ToList()));
    }

    private async Task<Result<OperacionPuntosResponse>> RegistrarAsync(
        RegistrarMovimientoRequest request,
        TipoMovimiento tipo,
        string? referencia,
        Func<Cliente, string?> aplicar,
        CancellationToken cancellationToken)
    {
        for (var intento = 1; intento <= MaxIntentos; intento++)
        {
            var cliente = await _clientes.ObtenerPorIdAsync(request.ClienteId, cancellationToken);

            if (cliente is null)
            {
                return Result<OperacionPuntosResponse>.Failure("cliente_no_encontrado");
            }

            if (!cliente.Activo)
            {
                return Result<OperacionPuntosResponse>.Failure("cuenta_inactiva");
            }

            try
            {
                var error = aplicar(cliente);

                if (error is not null)
                {
                    return Result<OperacionPuntosResponse>.Failure(error);
                }

                var movimiento = MovimientoPuntos.Crear(
                    cliente.Id,
                    tipo,
                    request.Cantidad,
                    request.Descripcion,
                    referencia,
                    _timeProvider.GetUtcNow().UtcDateTime);

                _movimientos.Agregar(movimiento);
                await _unitOfWork.GuardarCambiosAsync(cancellationToken);

                return Result<OperacionPuntosResponse>.Success(new OperacionPuntosResponse(
                    cliente.SaldoPuntos,
                    Mapear(movimiento)));
            }
            catch (RegistroDuplicadoException)
            {
                _unitOfWork.DescartarCambios();
                return Result<OperacionPuntosResponse>.Failure("referencia_duplicada");
            }
            catch (ConflictoConcurrenciaException)
            {
                _unitOfWork.DescartarCambios();

                if (intento == MaxIntentos)
                {
                    return Result<OperacionPuntosResponse>.Failure("conflicto_concurrencia");
                }
            }
        }

        return Result<OperacionPuntosResponse>.Failure("conflicto_concurrencia");
    }

    private static MovimientoResponse Mapear(MovimientoPuntos movimiento) =>
        new(
            movimiento.Id,
            movimiento.Tipo.ToString(),
            movimiento.Cantidad,
            movimiento.Descripcion,
            movimiento.ReferenciaOperacion,
            movimiento.FechaCreacionUtc);

    private static Dictionary<string, string[]> Validar(RegistrarMovimientoRequest request)
    {
        var errores = new Dictionary<string, string[]>();

        if (request.ClienteId == Guid.Empty)
        {
            errores["clienteId"] = ["El cliente es obligatorio."];
        }

        if (request.Cantidad <= 0)
        {
            errores["cantidad"] = ["La cantidad debe ser mayor a cero."];
        }

        if (string.IsNullOrWhiteSpace(request.Descripcion))
        {
            errores["descripcion"] = ["La descripción es obligatoria."];
        }
        else if (request.Descripcion.Trim().Length > LargoMaximoDescripcion)
        {
            errores["descripcion"] = [$"La descripción no puede superar los {LargoMaximoDescripcion} caracteres."];
        }

        if (request.ReferenciaOperacion is not null &&
            request.ReferenciaOperacion.Trim().Length > LargoMaximoReferencia)
        {
            errores["referenciaOperacion"] =
                [$"La referencia no puede superar los {LargoMaximoReferencia} caracteres."];
        }

        return errores;
    }

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}