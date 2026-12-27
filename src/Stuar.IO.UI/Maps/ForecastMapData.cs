using Stuar.IO.Contracts.Forecast;

namespace Stuar.IO.UI.Maps;

/// <summary>Predicción de MeteoSIX de un punto, en el formato que espera <c>js/coast-map.js</c>.</summary>
/// <param name="State">«ok», «notConfigured» (falta la clave), «noData» (MeteoSIX no da predicción) o «unavailable».</param>
public sealed record ForecastMapData(
    string State,
    IReadOnlyList<ForecastMapHour> Hours,
    IReadOnlyList<string> Notes,
    string? Models,
    string Credit,
    string Disclaimer)
{
    public static ForecastMapData WithState(string state) =>
        new(state, [], [], null, MeteoSixAttribution.ShortCredit, MeteoSixAttribution.Disclaimer);

    public static ForecastMapData From(PointForecastDto forecast)
    {
        var groups = Enum.GetValues<ForecastGroup>().Except(forecast.UnavailableGroups).ToList();
        var hours = forecast.Hours.Select(hour => new ForecastMapHour(
            hour.TimeUtc,
            ForecastText.Hour(hour.TimeUtc),
            groups.Select(g => new CoastMapSection(
                    ForecastText.GroupName(g),
                    ForecastText.Rows(g, hour) ?? [[ForecastText.NoForecastAtThisTime, "—"]]))
                .ToList())).ToList();

        return new ForecastMapData(
            hours.Count > 0 ? "ok" : "noData",
            hours,
            forecast.UnavailableGroups.Select(ForecastText.Unavailable).ToList(),
            forecast.Sources.Count > 0 ? ForecastText.Models(forecast.Sources) : null,
            MeteoSixAttribution.ShortCredit,
            MeteoSixAttribution.Disclaimer);
    }
}

/// <param name="Time">Hora prevista (UTC), con la que el navegador busca la del plazo elegido.</param>
/// <param name="Label">Hora local en texto, p. ej. «sáb 27 dic, 14:00».</param>
public sealed record ForecastMapHour(DateTimeOffset Time, string Label, IReadOnlyList<CoastMapSection> Sections);
