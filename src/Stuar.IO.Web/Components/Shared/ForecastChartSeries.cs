namespace Stuar.IO.Web.Components.Shared;

public enum ForecastChartKind
{
    Line,
    Column,
}

/// <summary>Una serie de una gráfica de predicción, alineada con las horas de la gráfica.</summary>
/// <param name="Name">Nombre de la variable (leyenda y ayuda emergente).</param>
/// <param name="Color">Color de la marca; los textos nunca lo usan.</param>
/// <param name="Values">Un valor por hora, <c>null</c> donde el modelo no da dato.</param>
/// <param name="Labels">Cada valor ya formateado con su unidad, para la ayuda emergente.</param>
public sealed record ForecastChartSeries(
    string Name,
    string Color,
    IReadOnlyList<double?> Values,
    IReadOnlyList<string?> Labels,
    ForecastChartKind Kind = ForecastChartKind.Line);
