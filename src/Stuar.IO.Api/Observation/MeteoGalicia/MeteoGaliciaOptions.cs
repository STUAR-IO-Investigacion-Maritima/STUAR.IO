using System.ComponentModel.DataAnnotations;

namespace Stuar.IO.Api.Observation.MeteoGalicia;

/// <summary>Configuración de los servicios JSON públicos de observación de MeteoGalicia.</summary>
public sealed class MeteoGaliciaOptions
{
    public const string SectionName = "MeteoGalicia";

    [Required]
    public Uri BaseUrl { get; set; } = new("https://servizos.meteogalicia.gal/mgrss/observacion/");

    /// <summary>Reutilización de las últimas medidas (se publican cada 10 minutos).</summary>
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>Reutilización del listado de estaciones, que cambia muy poco.</summary>
    public TimeSpan StationListCacheDuration { get; set; } = TimeSpan.FromHours(12);

    /// <summary>Distancia máxima al centro de una ría para considerar una estación «de costa».</summary>
    [Range(1, 50)]
    public double MaxDistanceToRiaKm { get; set; } = 12;

    /// <summary>Altitud máxima de la estación, para descartar estaciones de monte cercanas a la ría.</summary>
    [Range(0, 1000)]
    public double MaxAltitudeMeters { get; set; } = 100;
}
