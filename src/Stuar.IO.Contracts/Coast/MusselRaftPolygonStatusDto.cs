namespace Stuar.IO.Contracts.Coast;

/// <summary>Estado de un polígono de bateas, agregado a partir de las zonas de producción que lo forman.</summary>
/// <param name="Polygon">Nombre del polígono tal como lo usa <see cref="MusselRaftPolygonDto.Name"/>.</param>
public sealed record MusselRaftPolygonStatusDto(
    string Polygon,
    HarvestStatus Status,
    IReadOnlyList<ProductionZoneDto> Zones);

/// <summary>Estado de todos los polígonos de bateas.</summary>
/// <param name="UpdatedAt">Última actualización del estado publicada por el INTECMAR.</param>
/// <param name="UnmatchedZones">Zonas del INTECMAR que no se han podido asociar a ningún polígono.</param>
public sealed record MusselRaftPolygonStatusesDto(
    DateTimeOffset UpdatedAt,
    IReadOnlyList<MusselRaftPolygonStatusDto> Polygons,
    IReadOnlyList<ProductionZoneDto> UnmatchedZones);
