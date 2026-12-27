using System.Globalization;

namespace Stuar.IO.Contracts.Observation;

/// <summary>
/// Textos de atribución exigidos por el Observatorio Costeiro da Xunta de Galicia (OCXG).
/// Proceden de su aviso legal y del documento «Cómo citar» (observatoriocosteiro.xunta.gal/plataformas).
/// </summary>
public static class ObservatorioCosteiroAttribution
{
    public const string ObservatorioName = "Observatorio Costeiro da Xunta de Galicia";
    public const string ObservatorioUrl = "https://www.observatoriocosteiro.gal";
    public const string ObservatorioDisplayUrl = "www.observatoriocosteiro.gal";
    public const string RaiaName = "Observatorio RAIA";
    public const string RaiaUrl = "https://www.marnaraia.org";
    public const string RaiaDisplayUrl = "www.marnaraia.org";

    /// <summary>Organismos que, según el aviso legal, deben mencionarse expresamente como fuentes.</summary>
    public static IReadOnlyList<string> Sources { get; } = ["INTECMAR", "DXCASCC-MeteoGalicia", "CETMAR"];

    /// <summary>Mención de fuentes exigida por el aviso legal.</summary>
    public static string SourcesStatement => $"Fuentes: {JoinSpanish(Sources)}.";

    /// <summary>Exención de responsabilidad incluida en la fórmula de cita.</summary>
    public const string Disclaimer =
        "Este Observatorio no se hace responsable del uso de estos datos ni se vincula a las conclusiones sacadas con los mismos.";

    /// <summary>Pertenencia al Observatorio RAIA, incluida en la fórmula de cita.</summary>
    public const string RaiaStatement =
        $"El {ObservatorioName} forma parte del {RaiaName} ({RaiaDisplayUrl}).";

    /// <summary>
    /// Fórmula de cita en castellano del documento «Cómo citar»:
    /// «Los datos de (variables) de la (estación), entre las fechas dd/mm/yyyy y dd/mm/yyyy han sido
    /// cedidos gratuitamente por el Observatorio Costeiro da Xunta de Galicia (www.observatoriocosteiro.gal) para su uso.»
    /// </summary>
    public static string CiteData(IEnumerable<string> variables, string stationName, DateOnly from, DateOnly to) =>
        $"Los datos de {JoinSpanish(variables.Distinct(StringComparer.OrdinalIgnoreCase).ToList())} " +
        $"de la {StationPhrase(stationName)}, entre las fechas {Format(from)} y {Format(to)} " +
        $"han sido cedidos gratuitamente por el {ObservatorioName} ({ObservatorioDisplayUrl}) para su uso.";

    // «estación de (nombre)»: evita «estación Estación de Rande» cuando el nombre ya lo incluye.
    private static string StationPhrase(string name) =>
        name.StartsWith("Estación", StringComparison.OrdinalIgnoreCase) ? name : $"estación {name}";

    private static string Format(DateOnly date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    private static string JoinSpanish(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} y {items[^1]}"
    };
}
