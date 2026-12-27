namespace Stuar.IO.Contracts.Observation;

/// <summary>Estación meteorológica de MeteoGalicia situada junto a una ría, con sus últimas medidas.</summary>
/// <param name="RiaId">Ría más cercana (ver <c>RiaDto.Id</c>).</param>
/// <param name="DistanceToRiaKm">Distancia aproximada al centro de esa ría.</param>
public sealed record WeatherStationDto(
    int Id,
    string Name,
    string Municipality,
    string Province,
    double Latitude,
    double Longitude,
    double Altitude,
    string RiaId,
    string RiaName,
    double DistanceToRiaKm,
    DateTimeOffset? LastObservationUtc,
    IReadOnlyList<MeasurementDto> Measurements);
