namespace Stuar.IO.Contracts.Coast;

/// <summary>Polígono de bateas: zona del mar delimitada para el cultivo en bateas.</summary>
/// <param name="Name">Nombre del polígono, p. ej. «Cangas A».</param>
/// <param name="RaftCount">Número de bateas situadas en el polígono.</param>
/// <param name="Areas">Contorno de cada zona del polígono (algunos polígonos tienen dos zonas separadas).</param>
public sealed record MusselRaftPolygonDto(
    string Name,
    int RaftCount,
    IReadOnlyList<IReadOnlyList<GeoPointDto>> Areas);
