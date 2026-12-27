namespace Stuar.IO.Contracts.Observation;

/// <summary>
/// Atribución de los datos de MeteoGalicia. Las condiciones de reutilización de la Xunta de Galicia
/// obligan a citar la fuente y prohíben desnaturalizar el contenido.
/// </summary>
public static class MeteoGaliciaAttribution
{
    public const string Name = "MeteoGalicia";
    public const string Organisation = "Consellería de Medio Ambiente e Cambio Climático, Xunta de Galicia";
    public const string Url = "https://www.meteogalicia.gal";
    public const string DisplayUrl = "www.meteogalicia.gal";

    /// <summary>Mención breve para cada tarjeta de estación.</summary>
    public const string ShortCredit = $"Fuente: {Name}";

    /// <summary>Mención completa de la fuente.</summary>
    public const string SourcesStatement = $"Fuente: {Name} – {Organisation} ({DisplayUrl}).";
}
