using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Canjes.Dtos;
using LaCeleste.Application.Common;
using LaCeleste.Domain.Entities;
using LaCeleste.Domain.Enums;

namespace LaCeleste.Application.Canjes;

public sealed class CanjesService : ICanjesService
{
    private const int MaxIntentos = 3;
    private const int LargoMaximoIdempotencyKey = 100;

    private readonly ICanjeRepository _canjes;
    private readonly IClienteRepository _clientes;
    private readonly IPremioRepository _premios;
    private readonly IMovimientoPuntosRepository _movimientos;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CanjesService(
        ICanjeRepository canjes,
        IClienteRepository clientes,
        IPremioRepository premios,
        IMovimientoPuntosRepository movimientos,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _canjes = canjes;
        _clientes = clientes;
        _premios = premios;
        _movimientos = movimientos;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<CanjearResponse>> CanjearAsync(
        Guid clienteId,
        CanjearRequest request,
        CancellationToken cancellationToken = default)
    {
        var errores = Validar(request);

        if (errores.Count > 0)
        {
            return Result<CanjearResponse>.Invalid(errores);
        }

        var clave = request.IdempotencyKey.Trim();

        var repetido = await _canjes.ObtenerPorIdempotenciaAsync(clienteId, clave, cancellationToken);

        if (repetido is not null)
        {
            return Result<CanjearResponse>.Success(
                await MapearRepeticionAsync(repetido, cancellationToken));
        }

        for (var intento = 1; intento <= MaxIntentos; intento++)
        {
            var cliente = await _clientes.ObtenerPorIdAsync(clienteId, cancellationToken);

            if (cliente is null)
            {
                return Result<CanjearResponse>.Failure("cliente_no_encontrado");
            }

            if (!cliente.Activo)
            {
                return Result<CanjearResponse>.Failure("cuenta_inactiva");
            }

            var premio = await _premios.ObtenerPorIdAsync(request.PremioId, cancellationToken);

            if (premio is null)
            {
                return Result<CanjearResponse>.Failure("premio_no_encontrado");
            }

            if (!premio.Activo)
            {
                return Result<CanjearResponse>.Failure("premio_inactivo");
            }

            if (premio.Stock <= 0)
            {
                return Result<CanjearResponse>.Failure("sin_stock");
            }

            if (cliente.SaldoPuntos < premio.CostoPuntos)
            {
                return Result<CanjearResponse>.Failure("saldo_insuficiente");
            }

            var ahora = _timeProvider.GetUtcNow().UtcDateTime;
            var canje = Canje.Crear(cliente.Id, premio.Id, premio.CostoPuntos, clave, ahora);

            try
            {
                premio.DescontarStock();
                cliente.DebitarPuntos(premio.CostoPuntos);

                _movimientos.Agregar(MovimientoPuntos.Crear(
                    cliente.Id,
                    TipoMovimiento.Debito,
                    premio.CostoPuntos,
                    $"Canje de premio: {premio.Nombre}",
                    $"canje:{canje.Id}",
                    ahora));

                _canjes.Agregar(canje);

                await _unitOfWork.GuardarCambiosAsync(cancellationToken);

                return Result<CanjearResponse>.Success(new CanjearResponse(
                    canje.Id,
                    premio.Id,
                    premio.Nombre,
                    canje.PuntosUtilizados,
                    cliente.SaldoPuntos,
                    canje.Estado.ToString(),
                    canje.FechaCanjeUtc,
                    false));
            }
            catch (RegistroDuplicadoException)
            {
                _unitOfWork.DescartarCambios();

                var existente = await _canjes.ObtenerPorIdempotenciaAsync(clienteId, clave, cancellationToken);

                return existente is not null
                    ? Result<CanjearResponse>.Success(await MapearRepeticionAsync(existente, cancellationToken))
                    : Result<CanjearResponse>.Failure("referencia_duplicada");
            }
            catch (ConflictoConcurrenciaException)
            {
                _unitOfWork.DescartarCambios();

                if (intento == MaxIntentos)
                {
                    return Result<CanjearResponse>.Failure("conflicto_concurrencia");
                }
            }
        }

        return Result<CanjearResponse>.Failure("conflicto_concurrencia");
    }

    public async Task<Result<IReadOnlyList<CanjeResponse>>> ListarPorClienteAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default)
    {
        if (clienteId == Guid.Empty)
        {
            return Result<IReadOnlyList<CanjeResponse>>.Failure("cliente_no_encontrado");
        }

        var canjes = await _canjes.ListarPorClienteAsync(clienteId, cancellationToken);

        return Result<IReadOnlyList<CanjeResponse>>.Success(canjes.Select(Mapear).ToList());
    }

    public async Task<Result<IReadOnlyList<CanjeResponse>>> ListarPendientesAsync(
        CancellationToken cancellationToken = default)
    {
        var canjes = await _canjes.ListarPendientesAsync(cancellationToken);

        return Result<IReadOnlyList<CanjeResponse>>.Success(canjes.Select(Mapear).ToList());
    }

    public async Task<Result<CanjeResponse>> MarcarEntregadoAsync(
        Guid canjeId,
        CancellationToken cancellationToken = default)
    {
        if (canjeId == Guid.Empty)
        {
            return Result<CanjeResponse>.Failure("canje_no_encontrado");
        }

        var canje = await _canjes.ObtenerPorIdAsync(canjeId, cancellationToken);

        if (canje is null)
        {
            return Result<CanjeResponse>.Failure("canje_no_encontrado");
        }

        if (canje.Estado != EstadoCanje.Pendiente)
        {
            return Result<CanjeResponse>.Failure("canje_no_entregable");
        }

        try
        {
            canje.MarcarEntregado();
            await _unitOfWork.GuardarCambiosAsync(cancellationToken);
        }
        catch (ConflictoConcurrenciaException)
        {
            _unitOfWork.DescartarCambios();
            return Result<CanjeResponse>.Failure("conflicto_concurrencia");
        }

        return await DetalleAsync(canje.Id, cancellationToken);
    }

    public async Task<Result<CanjeResponse>> CancelarAsync(
        Guid canjeId,
        CancellationToken cancellationToken = default)
    {
        if (canjeId == Guid.Empty)
        {
            return Result<CanjeResponse>.Failure("canje_no_encontrado");
        }

        var canje = await _canjes.ObtenerPorIdAsync(canjeId, cancellationToken);

        if (canje is null)
        {
            return Result<CanjeResponse>.Failure("canje_no_encontrado");
        }

        if (canje.Estado != EstadoCanje.Pendiente)
        {
            return Result<CanjeResponse>.Failure("canje_no_cancelable");
        }

        var cliente = await _clientes.ObtenerPorIdAsync(canje.ClienteId, cancellationToken);

        if (cliente is null)
        {
            return Result<CanjeResponse>.Failure("cliente_no_encontrado");
        }

        var premio = await _premios.ObtenerPorIdAsync(canje.PremioId, cancellationToken);

        if (premio is null)
        {
            return Result<CanjeResponse>.Failure("premio_no_encontrado");
        }

        try
        {
            canje.Cancelar();
            cliente.AcreditarPuntos(canje.PuntosUtilizados);
            premio.ReponerStock();

            _movimientos.Agregar(MovimientoPuntos.Crear(
                cliente.Id,
                TipoMovimiento.Credito,
                canje.PuntosUtilizados,
                $"Devolucion por canje cancelado: {premio.Nombre}",
                $"cancelacion:{canje.Id}",
                _timeProvider.GetUtcNow().UtcDateTime));

            await _unitOfWork.GuardarCambiosAsync(cancellationToken);
        }
        catch (ConflictoConcurrenciaException)
        {
            _unitOfWork.DescartarCambios();
            return Result<CanjeResponse>.Failure("conflicto_concurrencia");
        }
        catch (RegistroDuplicadoException)
        {
            _unitOfWork.DescartarCambios();
            return Result<CanjeResponse>.Failure("canje_no_cancelable");
        }

        return await DetalleAsync(canje.Id, cancellationToken);
    }

    private async Task<Result<CanjeResponse>> DetalleAsync(
        Guid canjeId,
        CancellationToken cancellationToken)
    {
        var detalle = await _canjes.ObtenerDetalleAsync(canjeId, cancellationToken);

        return detalle is null
            ? Result<CanjeResponse>.Failure("canje_no_encontrado")
            : Result<CanjeResponse>.Success(Mapear(detalle));
    }

    private async Task<CanjearResponse> MapearRepeticionAsync(
        Canje canje,
        CancellationToken cancellationToken)
    {
        var cliente = await _clientes.ObtenerPorIdAsync(canje.ClienteId, cancellationToken);
        var premio = await _premios.ObtenerPorIdAsync(canje.PremioId, cancellationToken);

        return new CanjearResponse(
            canje.Id,
            canje.PremioId,
            premio?.Nombre ?? string.Empty,
            canje.PuntosUtilizados,
            cliente?.SaldoPuntos ?? 0,
            canje.Estado.ToString(),
            canje.FechaCanjeUtc,
            true);
    }

    private static CanjeResponse Mapear(CanjeDetalle detalle) =>
        new(
            detalle.Id,
            detalle.ClienteNombre,
            detalle.PremioNombre,
            detalle.PuntosUtilizados,
            detalle.Estado.ToString(),
            detalle.FechaCanjeUtc);

    private static Dictionary<string, string[]> Validar(CanjearRequest request)
    {
        var errores = new Dictionary<string, string[]>();

        if (request.PremioId == Guid.Empty)
        {
            errores["premioId"] = ["El premio es obligatorio."];
        }

        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            errores["idempotencyKey"] = ["La clave de idempotencia es obligatoria."];
        }
        else if (request.IdempotencyKey.Trim().Length > LargoMaximoIdempotencyKey)
        {
            errores["idempotencyKey"] =
                [$"La clave no puede superar los {LargoMaximoIdempotencyKey} caracteres."];
        }

        return errores;
    }
}