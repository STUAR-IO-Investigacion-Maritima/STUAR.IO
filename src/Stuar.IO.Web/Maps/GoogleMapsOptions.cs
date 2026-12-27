namespace Stuar.IO.Web.Maps;

/// <summary>
/// Configuración de Google Maps (sección <c>GoogleMaps</c>). La clave es de navegador: viaja en la página,
/// así que debe restringirse en Google Cloud a los dominios de la web y a la Maps JavaScript API.
/// No se guarda en el repositorio: se configura con user-secrets o con la variable <c>GoogleMaps__ApiKey</c>.
/// </summary>
public sealed class GoogleMapsOptions
{
    public const string SectionName = "GoogleMaps";

    public string? ApiKey { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
