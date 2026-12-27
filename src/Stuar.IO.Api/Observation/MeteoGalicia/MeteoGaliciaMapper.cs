using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Api.Observation.MeteoGalicia;

internal static class MeteoGaliciaMapper
{
    private const double MissingValue = -9999;

    /// <summary>lnCodigoValidacion: 1 = dato válido original, 5 = dato válido interpolado.</summary>
    private static readonly HashSet<int> ValidCodes = [1, 5];

    public static IReadOnlyList<MeasurementDto> ToMeasurements(MgLatest? latest)
    {
        if (latest?.ListaMedidas is not { } measures)
        {
            return [];
        }

        var time = new DateTimeOffset(DateTime.SpecifyKind(latest.InstanteLecturaUTC, DateTimeKind.Utc));

        return measures
            .Where(m => ValidCodes.Contains(m.LnCodigoValidacion) && m.Valor > MissingValue)
            .Select(m => (Measure: m, Definition: MeteoGaliciaParameters.Find(m.CodigoParametro)))
            .Where(x => x.Definition is not null)
            .OrderBy(x => x.Definition!.Order)
            .Select(x => new MeasurementDto(
                Code: x.Measure.CodigoParametro,
                Variable: x.Definition!.Variable,
                Title: x.Definition.Title,
                Category: x.Definition.Category,
                Value: x.Measure.Valor,
                Unit: NormaliseUnit(x.Measure.Unidade),
                Decimals: x.Definition.Decimals,
                TimeUtc: time))
            .ToList();
    }

    public static string NormaliseUnit(string? unit) => unit?.Trim() switch
    {
        null or "" => "",
        "ºC" => "°C",
        "º" => "°",
        "L/m2" => "L/m²",
        "W/m2" => "W/m²",
        var u => u
    };
}
