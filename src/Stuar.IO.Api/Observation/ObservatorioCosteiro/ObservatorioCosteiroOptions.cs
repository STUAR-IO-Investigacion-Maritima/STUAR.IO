using System.ComponentModel.DataAnnotations;

namespace Stuar.IO.Api.Observation.ObservatorioCosteiro;

/// <summary>Configuración de acceso a la API pública de plataformas del Observatorio Costeiro (Xunta de Galicia).</summary>
public sealed class ObservatorioCosteiroOptions
{
    public const string SectionName = "ObservatorioCosteiro";

    [Required]
    public Uri BaseUrl { get; set; } = new("https://apis-ext.xunta.gal/mgplatpubapi/v1/api/");

    /// <summary>
    /// Clave enviada en la cabecera <c>apikey</c>, facilitada por la Xunta de Galicia.
    /// No se guarda en el repositorio: configúrala con user-secrets o variables de entorno.
    /// </summary>
    public string? ApiKey { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>Tiempo que se reutiliza la respuesta antes de volver a consultar la fuente (los datos se publican cada 10 minutos).</summary>
    [Range(typeof(TimeSpan), "00:00:00", "01:00:00")]
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromMinutes(5);
}
