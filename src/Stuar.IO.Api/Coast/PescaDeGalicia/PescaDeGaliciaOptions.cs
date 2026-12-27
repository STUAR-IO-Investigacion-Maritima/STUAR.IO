using System.ComponentModel.DataAnnotations;

namespace Stuar.IO.Api.Coast.PescaDeGalicia;

/// <summary>Configuración del visor de cuadrículas de Pesca de Galicia (Consellería do Mar).</summary>
public sealed class PescaDeGaliciaOptions
{
    public const string SectionName = "PescaDeGalicia";

    [Required]
    public Uri BaseUrl { get; set; } = new("https://www.pescadegalicia.gal/");

    /// <summary>Reutilización de los datos descargados. Las bateas y polígonos cambian muy poco.</summary>
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(24);
}
