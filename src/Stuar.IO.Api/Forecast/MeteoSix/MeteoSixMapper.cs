using System.Globalization;
using System.Text.Json;
using Stuar.IO.Contracts.Forecast;

namespace Stuar.IO.Api.Forecast.MeteoSix;

/// <summary>Convierte las respuestas de MeteoSIX en la predicción horaria de un punto.</summary>
internal static class MeteoSixMapper
{
    /// <summary>
    /// Variables que se piden a MeteoSIX, en una petición por grupo: cada grupo sale de un modelo distinto y, si el
    /// punto queda fuera de la malla de uno (p. ej. del oleaje), los demás siguen respondiendo.
    /// </summary>
    public static readonly IReadOnlyDictionary<ForecastGroup, string[]> Variables = new Dictionary<ForecastGroup, string[]>
    {
        [ForecastGroup.Atmosphere] =
        [
            "sky_state", "temperature", "precipitation_amount", "wind", "relative_humidity",
            "cloud_area_fraction", "air_pressure_at_sea_level",
        ],
        [ForecastGroup.Waves] = ["significative_wave_height", "mean_wave_direction", "relative_peak_period"],
        [ForecastGroup.Ocean] = ["sea_water_temperature", "sea_water_salinity"],
    };

    /// <summary>Valor con el que MeteoSIX marca la ausencia de dato.</summary>
    private const double NoData = -9999;

    private static readonly string[] TimeFormats = ["yyyy-MM-dd'T'HH:mm:sszz", "yyyy-MM-dd'T'HH:mm:sszzz"];

    /// <summary>Une las respuestas de los distintos grupos en una lista de horas, sin las horas ya pasadas.</summary>
    public static (IReadOnlyList<ForecastHourDto> Hours, IReadOnlyList<ForecastSourceDto> Sources) Merge(
        IEnumerable<MsFeature> features, DateTimeOffset now)
    {
        var currentHour = new DateTimeOffset(now.UtcDateTime.Date.AddHours(now.UtcDateTime.Hour), TimeSpan.Zero);
        var hours = new SortedDictionary<DateTimeOffset, ForecastHourDto>();
        var sources = new List<ForecastSourceDto>();

        var variables = features
            .SelectMany(f => f.Properties?.Days ?? [])
            .SelectMany(d => d.Variables ?? []);
        foreach (var variable in variables)
        {
            if (variable.Name is null)
            {
                continue;
            }

            var hasData = false;
            foreach (var value in variable.Values ?? [])
            {
                if (!TryParseTime(value.TimeInstant, out var time) || time < currentHour)
                {
                    continue;
                }

                var hour = hours.GetValueOrDefault(time) ?? new ForecastHourDto(time);
                if (Apply(hour, variable.Name, value) is { } updated)
                {
                    hours[time] = updated;
                    hasData = true;
                }
            }

            var source = new ForecastSourceDto(variable.Name, variable.Model ?? "?", variable.Grid);
            if (hasData && !sources.Contains(source))
            {
                sources.Add(source);
            }
        }

        return (hours.Values.ToList(), sources);
    }

    /// <summary>La hora con el valor de la variable, o <c>null</c> si MeteoSIX no da dato.</summary>
    private static ForecastHourDto? Apply(ForecastHourDto hour, string variable, MsValue value)
    {
        switch (variable)
        {
            case "sky_state":
                return value.Value.ValueKind == JsonValueKind.String && value.Value.GetString() is { Length: > 0 } sky
                    ? hour with { SkyState = sky }
                    : null;
            case "wind":
                var speed = Valid(value.ModuleValue);
                return speed is null ? null : hour with { WindSpeed = speed, WindDirection = Valid(value.DirectionValue) };
        }

        if (Number(value.Value) is not { } number)
        {
            return null;
        }

        return variable switch
        {
            "temperature" => hour with { Temperature = number },
            "precipitation_amount" => hour with { Precipitation = number },
            "relative_humidity" => hour with { RelativeHumidity = number },
            "cloud_area_fraction" => hour with { CloudCover = number },
            "air_pressure_at_sea_level" => hour with { Pressure = number },
            "significative_wave_height" => hour with { WaveHeight = number },
            // Declara grados, pero el modelo WW3 devuelve valores entre -1 y 0 cuyo significado no está documentado:
            // mejor sin dirección que con una equivocada.
            "mean_wave_direction" => hour with { WaveDirection = number is >= 0 and <= 360 ? number : null },
            "relative_peak_period" => hour with { WavePeriod = number },
            "sea_water_temperature" => hour with { SeaTemperature = number },
            "sea_water_salinity" => hour with { Salinity = number },
            _ => null,
        };
    }

    private static double? Number(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Number => Valid(element.GetDouble()),
        JsonValueKind.String when double.TryParse(element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => Valid(parsed),
        _ => null,
    };

    private static double? Valid(double? value) => value is { } v && v > NoData && double.IsFinite(v) ? v : null;

    /// <summary>MeteoSIX escribe la hora con desfase abreviado («2026-12-27T13:00:00+01»).</summary>
    internal static bool TryParseTime(string? text, out DateTimeOffset utc)
    {
        if (DateTimeOffset.TryParseExact(text, TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            || DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out parsed))
        {
            utc = parsed.ToUniversalTime();
            return true;
        }

        utc = default;
        return false;
    }
}
