using System.Net;
using System.Text.RegularExpressions;
using Stuar.IO.Api.Geo;
using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Api.Observation.ObservatorioCosteiro;

/// <summary>Traduce la respuesta del Observatorio Costeiro a los contratos de Stuar.io.</summary>
internal static partial class ObservatorioCosteiroMapper
{
    // Criterios que aplica la propia web del Observatorio al mostrar las últimas medidas.
    private const int ValidCode = 1;          // codigoValidacion: 1 = dato válido
    private const double MissingValue = -9999;
    private const int TenMinuteInterval = 1;  // idTipoIntervalo: 1 = 10 minutal (tiempo real)
    private const int UtmZone = 29;           // "UTM - ETRS89 (EPSG: 25829)"

    private static readonly Dictionary<string, (string Variable, MeasurementCategory Category)> Parameters =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["TAU"] = ("temperatura del agua", MeasurementCategory.Water),
            ["SAL"] = ("salinidad del agua", MeasurementCategory.Water),
            ["CON"] = ("conductividad del agua", MeasurementCategory.Water),
            ["AD"] = ("anomalía de la densidad del agua", MeasurementCategory.Water),
            ["PRAU"] = ("presión de la columna de agua", MeasurementCategory.Water),
            ["O2"] = ("oxígeno disuelto", MeasurementCategory.Water),
            ["TA"] = ("temperatura del aire", MeasurementCategory.Air),
            ["TO"] = ("temperatura de rocío", MeasurementCategory.Air),
            ["HR"] = ("humedad relativa del aire", MeasurementCategory.Air),
            ["VV"] = ("velocidad del viento", MeasurementCategory.Wind),
            ["DV"] = ("dirección del viento", MeasurementCategory.Wind),
            ["VC"] = ("velocidad de la corriente", MeasurementCategory.Currents),
        };

    public static PlatformDto ToPlatform(OcBoia boia)
    {
        var measurements = (boia.Ultimasmedicions ?? [])
            .Where(p => !IsCurrentProfileComponent(p.CodigoParametro))
            .Select(p => (Parameter: p, Last: p.Medicions?.FirstOrDefault()))
            .Where(x => x.Last is { CodigoValidacion: ValidCode, IdTipoIntervalo: TenMinuteInterval }
                        && x.Last.Valor > MissingValue)
            .OrderBy(x => Category(x.Parameter.CodigoParametro))
            .ThenBy(x => x.Parameter.OrdeP ?? int.MaxValue)
            .ThenBy(x => x.Parameter.OrdeT ?? int.MaxValue)
            .Select(x => new MeasurementDto(
                Code: x.Parameter.CodigoParametro,
                Variable: Variable(x.Parameter),
                Title: x.Parameter.TituloWEs ?? x.Parameter.DescricionParametroES ?? x.Parameter.CodigoParametro,
                Category: Category(x.Parameter.CodigoParametro),
                Value: x.Last!.Valor,
                Unit: NormaliseUnit(x.Parameter.Unidade),
                Decimals: Math.Clamp(x.Parameter.Precision ?? 2, 0, 6),
                TimeUtc: x.Last.Data.ToUniversalTime()))
            .ToList();

        var (lat, lon) = boia.Coordenadas is { } c ? UtmConverter.ToLatLon(c.Lng, c.Lat, UtmZone) : (0d, 0d);

        return new PlatformDto(
            Id: boia.Id,
            Name: boia.Nome.Trim(),
            Municipality: TitleCase(boia.Concello),
            Province: boia.Provincia?.Trim() ?? "",
            WmoCode: boia.CodigoWM0,
            Latitude: Math.Round(lat, 5),
            Longitude: Math.Round(lon, 5),
            Note: PlainText(boia.NotaHtmles),
            LastObservationUtc: measurements.Count > 0 ? measurements.Max(m => m.TimeUtc) : null,
            Measurements: measurements);
    }

    /// <summary>Componentes U/V/W de los perfiles de corriente (ADCP) por celda: V-U04, V-V04, V-W04…</summary>
    private static bool IsCurrentProfileComponent(string code) => CurrentProfileRegex().IsMatch(code);

    private static MeasurementCategory Category(string code) =>
        Parameters.TryGetValue(code, out var p) ? p.Category : MeasurementCategory.Other;

    private static string Variable(OcParametro p) =>
        Parameters.TryGetValue(p.CodigoParametro, out var known)
            ? known.Variable
            : (p.DescricionParametroES ?? p.CodigoParametro).Trim().ToLowerInvariant();

    private static string NormaliseUnit(string? unit) => unit?.Trim() is { Length: > 0 } u && u != "-" ? u : "";

    private static string TitleCase(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? ""
            : System.Globalization.CultureInfo.GetCultureInfo("es-ES").TextInfo.ToTitleCase(value.Trim().ToLowerInvariant());

    private static string? PlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var text = WebUtility.HtmlDecode(HtmlTagRegex().Replace(html, " "));
        return WhitespaceRegex().Replace(text, " ").Trim() is { Length: > 0 } t ? t : null;
    }

    [GeneratedRegex(@"^V-[UVW]\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex CurrentProfileRegex();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
