namespace Stuar.IO.Contracts.Forecast;

/// <summary>Predicción numérica horaria de MeteoSIX (MeteoGalicia) para un punto de la costa.</summary>
/// <param name="Latitude">Latitud del punto consultado (redondeada a la malla de la caché).</param>
/// <param name="Longitude">Longitud del punto consultado (redondeada a la malla de la caché).</param>
/// <param name="RetrievedUtc">Momento en que se consultó MeteoSIX.</param>
/// <param name="Hours">Horas previstas, de la más próxima a la más lejana.</param>
/// <param name="Sources">Modelo y malla de MeteoSIX de cada variable.</param>
/// <param name="UnavailableGroups">Grupos sin predicción en el punto (p. ej. el oleaje dentro de una ría que el modelo no cubre).</param>
public sealed record PointForecastDto(
    double Latitude,
    double Longitude,
    DateTimeOffset RetrievedUtc,
    IReadOnlyList<ForecastHourDto> Hours,
    IReadOnlyList<ForecastSourceDto> Sources,
    IReadOnlyList<ForecastGroup> UnavailableGroups);

/// <summary>Grupos de variables, que MeteoSIX calcula con modelos distintos.</summary>
public enum ForecastGroup
{
    /// <summary>Atmósfera (modelo WRF).</summary>
    Atmosphere,

    /// <summary>Oleaje (modelos SWAN y WW3).</summary>
    Waves,

    /// <summary>Agua: temperatura y salinidad (modelos MOHID y ROMS).</summary>
    Ocean,
}

/// <summary>Valores previstos para una hora. Cada valor es <c>null</c> si el modelo no lo da para esa hora.</summary>
public sealed record ForecastHourDto(DateTimeOffset TimeUtc)
{
    /// <summary>Estado del cielo con el código de MeteoSIX (SUNNY, CLOUDY, RAIN…).</summary>
    public string? SkyState { get; init; }

    /// <summary>Temperatura del aire, en °C.</summary>
    public double? Temperature { get; init; }

    /// <summary>Precipitación acumulada en la hora anterior, en l/m².</summary>
    public double? Precipitation { get; init; }

    /// <summary>Velocidad del viento, en km/h.</summary>
    public double? WindSpeed { get; init; }

    /// <summary>Dirección de procedencia del viento, en grados.</summary>
    public double? WindDirection { get; init; }

    /// <summary>Humedad relativa, en %.</summary>
    public double? RelativeHumidity { get; init; }

    /// <summary>Nubosidad, en %.</summary>
    public double? CloudCover { get; init; }

    /// <summary>Presión a nivel del mar, en hPa.</summary>
    public double? Pressure { get; init; }

    /// <summary>Altura significativa del oleaje, en m.</summary>
    public double? WaveHeight { get; init; }

    /// <summary>Dirección media de procedencia del oleaje, en grados.</summary>
    public double? WaveDirection { get; init; }

    /// <summary>Periodo de pico del oleaje, en s.</summary>
    public double? WavePeriod { get; init; }

    /// <summary>Temperatura del agua en superficie, en °C.</summary>
    public double? SeaTemperature { get; init; }

    /// <summary>Salinidad del agua en superficie, en PSU.</summary>
    public double? Salinity { get; init; }
}

/// <param name="Variable">Nombre de la variable en MeteoSIX (temperature, wind…).</param>
/// <param name="Model">Modelo numérico (WRF, SWAN, WW3, MOHID, ROMS).</param>
/// <param name="Grid">Malla del modelo (RiasBaixas1Km, Arousa…), si MeteoSIX la indica.</param>
public sealed record ForecastSourceDto(string Variable, string Model, string? Grid);
