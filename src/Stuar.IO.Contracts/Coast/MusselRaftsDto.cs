namespace Stuar.IO.Contracts.Coast;

/// <summary>Bateas de cultivo de mejillón de Galicia y polígonos en los que se agrupan.</summary>
/// <param name="RetrievedUtc">Momento en que se obtuvieron los datos de la fuente.</param>
public sealed record MusselRaftsDto(
    IReadOnlyList<MusselRaftPolygonDto> Polygons,
    IReadOnlyList<MusselRaftDto> Rafts,
    DateTimeOffset RetrievedUtc);
