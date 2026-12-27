namespace Stuar.IO.Contracts.Coast;

/// <summary>
/// Cita del servicio de estado de las zonas de producción del INTECMAR. Se rige por el aviso legal de la Xunta de
/// Galicia: reutilización permitida citando la fuente y sin desnaturalizar la información.
/// </summary>
public static class IntecmarAttribution
{
    public const string Name = "INTECMAR";
    public const string FullName = "Instituto Tecnolóxico para o Control do Medio Mariño de Galicia";
    public const string Organisation = "Consellería do Mar, Xunta de Galicia";
    public const string Url = "https://www.intecmar.gal";
    public const string DisplayUrl = "www.intecmar.gal";
    public const string StatusMapUrl = "http://sig.intecmar.gal/EstadoZonas";

    public const string ShortCredit = $"Estado de los polígonos: {Name}";

    public const string SourcesStatement =
        $"Estado de las zonas de producción: {Name} – {FullName}, {Organisation} ({DisplayUrl}).";

    /// <summary>El estado mostrado es informativo; la situación oficial es la de las resoluciones.</summary>
    public const string Disclaimer =
        "Información orientativa. La situación oficial de cada zona es la que establecen las resoluciones de apertura y cierre del INTECMAR.";
}
