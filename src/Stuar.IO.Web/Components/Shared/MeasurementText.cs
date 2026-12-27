using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Web.Components.Shared;

/// <summary>Textos y formatos de las medidas, comunes a las tarjetas y al mapa.</summary>
public static class MeasurementText
{
    /// <summary>Antigüedad a partir de la cual el último dato se considera desactualizado.</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromHours(3);

    public static bool IsStale(DateTimeOffset? lastObservationUtc) =>
        lastObservationUtc is not { } last || DateTimeOffset.UtcNow - last > StaleAfter;

    public static string CategoryName(MeasurementCategory category) => category switch
    {
        MeasurementCategory.Water => "Agua",
        MeasurementCategory.Air => "Aire",
        MeasurementCategory.Wind => "Viento",
        MeasurementCategory.Currents => "Corrientes",
        MeasurementCategory.Rain => "Precipitación",
        MeasurementCategory.Radiation => "Radiación",
        _ => "Otras variables"
    };

    public static string Value(MeasurementDto measurement) =>
        measurement.Value.ToString("N" + measurement.Decimals, LocalTime.Culture)
        + (string.IsNullOrEmpty(measurement.Unit) ? "" : " " + measurement.Unit);

    /// <summary>Ancla de la tarjeta de una estación de MeteoGalicia en la página de Observación.</summary>
    public static string StationAnchor(int stationId) => $"estacion-{stationId}";

    /// <summary>Ancla de la tarjeta de una plataforma del Observatorio Costeiro en la página de Observación.</summary>
    public static string PlatformAnchor(int platformId) => $"plataforma-{platformId}";

    /// <summary>
    /// Cita de los datos de una plataforma con la fórmula del documento «Cómo citar» del Observatorio Costeiro:
    /// variables, estación y fechas de los datos mostrados.
    /// </summary>
    public static string? PlatformCitation(PlatformDto platform) => platform.Measurements.Count == 0
        ? null
        : ObservatorioCosteiroAttribution.CiteData(
            platform.Measurements.Select(m => m.Variable),
            platform.Name,
            LocalTime.Date(platform.Measurements.Min(m => m.TimeUtc)),
            LocalTime.Date(platform.Measurements.Max(m => m.TimeUtc)));
}
