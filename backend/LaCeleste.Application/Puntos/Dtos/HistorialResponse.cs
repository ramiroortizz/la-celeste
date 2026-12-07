namespace LaCeleste.Application.Puntos.Dtos;

public sealed record HistorialResponse(
    int Pagina,
    int Tamano,
    int Total,
    IReadOnlyList<MovimientoResponse> Items);