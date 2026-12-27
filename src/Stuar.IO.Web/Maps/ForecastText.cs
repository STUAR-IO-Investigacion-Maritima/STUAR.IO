using Stuar.IO.Contracts.Forecast;
using Stuar.IO.Web.Components.Shared;

namespace Stuar.IO.Web.Maps;

/// <summary>Textos en castellano de la predicción de MeteoSIX.</summary>
internal static class ForecastText
{
    private static readonly string[] Compass =
        ["N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSO", "SO", "OSO", "O", "ONO", "NO", "NNO"];

    public const string NoForecastAtThisTime = "Sin predicción a este plazo";

    public static string GroupName(ForecastGroup group) => group switch
    {
        ForecastGroup.Atmosphere => "Atmósfera",
        ForecastGroup.Waves => "Oleaje",
        ForecastGroup.Ocean => "Agua",
        _ => group.ToString(),
    };

    public static string Unavailable(ForecastGroup group) => group switch
    {
        ForecastGroup.Waves => "MeteoSIX no da predicción de oleaje en este punto.",
        ForecastGroup.Ocean => "MeteoSIX no da predicción de temperatura ni salinidad del agua en este punto.",
        _ => "MeteoSIX no da predicción atmosférica en este punto.",
    };

    /// <summary>Estados del cielo de MeteoSIX.</summary>
    public static string SkyState(string code) => code.ToUpperInvariant() switch
    {
        "SUNNY" => "Despejado",
        "HIGH_CLOUDS" => "Nubes altas",
        "PARTLY_CLOUDY" => "Nubes y claros",
        "OVERCAST" => "Muy nuboso",
        "CLOUDY" => "Nuboso",
        "FOG" => "Niebla",
        "SHOWERS" => "Chubascos",
        "OVERCAST_AND_SHOWERS" => "Muy nuboso con chubascos",
        "INTERMITENT_SNOW" => "Nieve intermitente",
        "DRIZZLE" => "Llovizna",
        "RAIN" => "Lluvia",
        "SNOW" => "Nieve",
        "STORMS" => "Tormentas",
        "MIST" => "Neblina",
        "FOG_BANK" => "Bancos de niebla",
        "MID_CLOUDS" => "Nubes medias",
        "WEAK_RAIN" => "Lluvia débil",
        "WEAK_SHOWERS" => "Chubascos débiles",
        "STORM_THEN_CLOUDY" => "Tormenta y después nuboso",
        "MELTED_SNOW" => "Aguanieve",
        "RAIN_HAIL" => "Lluvia con granizo",
        _ => code,
    };

    /// <summary>Rumbo de procedencia en 16 puntos, p. ej. «del NO (315°)».</summary>
    public static string From(double degrees)
    {
        var normalized = ((degrees % 360) + 360) % 360;
        var point = Compass[(int)Math.Round(normalized / 22.5) % 16];
        return $"del {point} ({Number(normalized, 0)}°)";
    }

    public static string Number(double value, int decimals) => value.ToString("N" + decimals, LocalTime.Culture);

    /// <summary>Hora local de la predicción, p. ej. «sáb 27 dic, 14:00».</summary>
    public static string Hour(DateTimeOffset utc) =>
        LocalTime.ToMadrid(utc).ToString("ddd d MMM, HH:mm", LocalTime.Culture).Replace(".", "", StringComparison.Ordinal);

    /// <summary>Filas de cada grupo para una hora; <c>null</c> si el modelo no da ningún valor del grupo.</summary>
    public static List<string[]>? Rows(ForecastGroup group, ForecastHourDto hour)
    {
        var rows = new List<string[]>();
        void Add(string label, string? value)
        {
            if (value is not null)
            {
                rows.Add([label, value]);
            }
        }

        switch (group)
        {
            case ForecastGroup.Atmosphere:
                Add("Cielo", hour.SkyState is { } sky ? SkyState(sky) : null);
                Add("Temperatura", hour.Temperature is { } t ? $"{Number(t, 0)} °C" : null);
                Add("Viento", hour.WindSpeed is { } w
                    ? $"{Number(w, 0)} km/h" + (hour.WindDirection is { } wd ? $" {From(wd)}" : "")
                    : null);
                Add("Precipitación (1 h)", hour.Precipitation is { } p ? $"{Number(p, 1)} l/m²" : null);
                Add("Humedad relativa", hour.RelativeHumidity is { } h ? $"{Number(h, 0)} %" : null);
                Add("Nubosidad", hour.CloudCover is { } c ? $"{Number(c, 0)} %" : null);
                Add("Presión", hour.Pressure is { } pr ? $"{Number(pr, 0)} hPa" : null);
                break;
            case ForecastGroup.Waves:
                Add("Altura significativa", hour.WaveHeight is { } wh ? $"{Number(wh, 1)} m" : null);
                Add("Dirección", hour.WaveDirection is { } d ? From(d) : null);
                Add("Periodo de pico", hour.WavePeriod is { } tp ? $"{Number(tp, 0)} s" : null);
                break;
            case ForecastGroup.Ocean:
                Add("Temperatura del agua", hour.SeaTemperature is { } st ? $"{Number(st, 1)} °C" : null);
                Add("Salinidad", hour.Salinity is { } s ? $"{Number(s, 1)} PSU" : null);
                break;
        }

        return rows.Count > 0 ? rows : null;
    }

    /// <summary>Modelos usados, p. ej. «WRF (RiasBaixas1Km) · SWAN (Galicia)».</summary>
    public static string Models(IEnumerable<ForecastSourceDto> sources) => string.Join(" · ", sources
        .Select(s => s.Grid is { Length: > 0 } grid ? $"{s.Model} ({grid})" : s.Model)
        .Distinct(StringComparer.OrdinalIgnoreCase));
}
