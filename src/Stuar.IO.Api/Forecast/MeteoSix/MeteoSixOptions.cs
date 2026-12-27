using System.ComponentModel.DataAnnotations;

namespace Stuar.IO.Api.Forecast.MeteoSix;

/// <summary>Configuración de acceso a la API de MeteoSIX (predicción numérica de MeteoGalicia).</summary>
public sealed class MeteoSixOptions
{
    public const string SectionName = "MeteoSix";

    [Required]
    public Uri BaseUrl { get; set; } = new("https://servizos.meteogalicia.gal/apiv5/");

    /// <summary>
    /// Clave gratuita de MeteoGalicia, que viaja en el parámetro <c>API_KEY</c> de cada petición.
    /// No se guarda en el repositorio: configúrala con user-secrets o variables de entorno.
    /// </summary>
    public string? ApiKey { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>
    /// Tiempo que se reutiliza la predicción de un punto. Los modelos se ejecutan dos veces al día, así que una hora
    /// basta para no repetir peticiones sin servir predicciones atrasadas.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00", "06:00:00")]
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Malla, en grados, a la que se redondean los puntos para compartir la caché: 0,005° son unos 500 m, del orden
    /// de la resolución de los modelos de las rías (WRF a 1 km, MOHID a 0,003°).
    /// </summary>
    [Range(0.001, 0.05)]
    public double GridDegrees { get; set; } = 0.005;
}
