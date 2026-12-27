namespace Stuar.IO.Contracts.Rias;

/// <summary>Ría gallega. Las coordenadas son el centro aproximado de la ría (WGS84).</summary>
public sealed record RiaDto(
    string Id,
    string Name,
    RiaZone Zone,
    double Latitude,
    double Longitude);
