namespace Stuar.IO.Contracts.Coast;

/// <summary>
/// Cita de los datos del visor de cuadrículas de Pesca de Galicia (Consellería do Mar). Su aviso legal autoriza la
/// reutilización, también comercial, siempre que se cite la fuente y no se desnaturalice la información.
/// </summary>
public static class PescaDeGaliciaAttribution
{
    public const string Name = "Pesca de Galicia";
    public const string Organisation = "Consellería do Mar, Xunta de Galicia";
    public const string Url = "https://www.pescadegalicia.gal";
    public const string DisplayUrl = "www.pescadegalicia.gal";
    public const string ViewerUrl = "https://www.pescadegalicia.gal/ubicacion-cuadriculas/visor";

    /// <summary>Mención breve para el mapa.</summary>
    public const string ShortCredit = $"Bateas: {Organisation} ({Name})";

    /// <summary>Mención completa.</summary>
    public const string SourcesStatement =
        $"Ubicación de las bateas y polígonos: {Name} – {Organisation} ({DisplayUrl}), visor de cuadrículas y Rexistro de establecementos de acuicultura.";
}
