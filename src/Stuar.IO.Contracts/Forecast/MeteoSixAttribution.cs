using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Contracts.Forecast;

/// <summary>
/// Atribución de la predicción de MeteoSIX, el servicio de predicción numérica de MeteoGalicia. Las condiciones de
/// reutilización de la Xunta de Galicia obligan a citar la fuente y prohíben desnaturalizar el contenido.
/// </summary>
public static class MeteoSixAttribution
{
    public const string Name = "MeteoSIX";
    public const string Url = "https://www.meteogalicia.gal/web/modelos-numericos/meteosix";

    /// <summary>Mención breve para cada ficha de predicción.</summary>
    public const string ShortCredit = $"Predicción: {Name} – {MeteoGaliciaAttribution.Name}";

    /// <summary>Mención completa de la fuente.</summary>
    public const string SourcesStatement =
        $"Predicción: {Name}, de {MeteoGaliciaAttribution.Name} – {MeteoGaliciaAttribution.Organisation} ({MeteoGaliciaAttribution.DisplayUrl}).";

    /// <summary>MeteoGalicia advierte de que estos datos salen directamente de los modelos, sin supervisión de un predictor.</summary>
    public const string Disclaimer =
        "Predicción numérica automática de los modelos de MeteoGalicia, sin revisión de un predictor. Orientativa.";
}
