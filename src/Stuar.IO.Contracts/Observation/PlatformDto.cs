namespace Stuar.IO.Contracts.Observation;

/// <summary>Plataforma océano-meteorológica (boya o estación) con sus últimas medidas.</summary>
public sealed record PlatformDto(
    int Id,
    string Name,
    string Municipality,
    string Province,
    int? WmoCode,
    double Latitude,
    double Longitude,
    string? Note,
    DateTimeOffset? LastObservationUtc,
    IReadOnlyList<MeasurementDto> Measurements);
