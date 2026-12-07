using LaCeleste.Application.Abstractions.Persistence;
using LaCeleste.Application.Common;
using LaCeleste.Application.Premios.Dtos;
using LaCeleste.Domain.Entities;

namespace LaCeleste.Application.Premios;

public sealed class PremiosService : IPremiosService
{
    private const int LargoMaximoNombre = 150;
    private const int LargoMaximoDescripcion = 500;

    private readonly IPremioRepository _premios;
    private readonly IUnitOfWork _unitOfWork;

    public PremiosService(IPremioRepository premios, IUnitOfWork unitOfWork)
    {
        _premios = premios;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PremioResponse>> CrearAsync(
        CrearPremioRequest request,
        CancellationToken cancellationToken = default)
    {
        var errores = ValidarCreacion(request);

        if (errores.Count > 0)
        {
            return Result<PremioResponse>.Invalid(errores);
        }

        var premio = Premio.Crear(
            request.Nombre,
            request.Descripcion,
            request.CostoPuntos,
            request.Stock);

        _premios.Agregar(premio);
        await _unitOfWork.GuardarCambiosAsync(cancellationToken);

        return Result<PremioResponse>.Success(Mapear(premio));
    }

    public async Task<Result<IReadOnlyList<PremioResponse>>> ListarActivosAsync(
        CancellationToken cancellationToken = default)
    {
        var premios = await _premios.ListarActivosAsync(cancellationToken);

        return Result<IReadOnlyList<PremioResponse>>.Success(
            premios.Select(Mapear).ToList());
    }

    public async Task<Result<PremioResponse>> ReponerStockAsync(
        Guid premioId,
        ReponerStockRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Cantidad <= 0)
        {
            return Result<PremioResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["cantidad"] = ["La cantidad debe ser mayor a cero."]
            });
        }

        return await ModificarAsync(premioId, premio => premio.ReponerStock(request.Cantidad), cancellationToken);
    }

    public async Task<Result<PremioResponse>> CambiarEstadoAsync(
        Guid premioId,
        CambiarEstadoPremioRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ModificarAsync(
            premioId,
            premio =>
            {
                if (request.Activo)
                {
                    premio.Activar();
                }
                else
                {
                    premio.Desactivar();
                }
            },
            cancellationToken);
    }

    private async Task<Result<PremioResponse>> ModificarAsync(
        Guid premioId,
        Action<Premio> modificar,
        CancellationToken cancellationToken)
    {
        if (premioId == Guid.Empty)
        {
            return Result<PremioResponse>.Failure("premio_no_encontrado");
        }

        try
        {
            var premio = await _premios.ObtenerPorIdAsync(premioId, cancellationToken);

            if (premio is null)
            {
                return Result<PremioResponse>.Failure("premio_no_encontrado");
            }

            modificar(premio);
            await _unitOfWork.GuardarCambiosAsync(cancellationToken);

            return Result<PremioResponse>.Success(Mapear(premio));
        }
        catch (ConflictoConcurrenciaException)
        {
            _unitOfWork.DescartarCambios();
            return Result<PremioResponse>.Failure("conflicto_concurrencia");
        }
    }

    private static PremioResponse Mapear(Premio premio) =>
        new(
            premio.Id,
            premio.Nombre,
            premio.Descripcion,
            premio.CostoPuntos,
            premio.Stock,
            premio.Activo);

    private static Dictionary<string, string[]> ValidarCreacion(CrearPremioRequest request)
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

        if (request.CostoPuntos <= 0)
        {
            errores["costoPuntos"] = ["El costo debe ser mayor a cero."];
        }

        if (request.Stock < 0)
        {
            errores["stock"] = ["El stock no puede ser negativo."];
        }

        return errores;
    }
}