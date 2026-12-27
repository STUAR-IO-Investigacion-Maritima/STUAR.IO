using System.ComponentModel.DataAnnotations;

namespace Stuar.IO.Api.Coast.Intecmar;

/// <summary>Configuración del servicio REST de estado de las zonas de producción del INTECMAR (no requiere clave).</summary>
public sealed class IntecmarOptions
{
    public const string SectionName = "Intecmar";

    [Required]
    public Uri BaseUrl { get; set; } = new("https://www.intecmar.gal/Api/EstadoZonasProducion/");

    /// <summary>
    /// Reutilización del estado descargado. El INTECMAR lo actualiza normalmente una vez al día, pero un cierre debe
    /// verse cuanto antes, y si la fuente falla no se sirven datos antiguos.
    /// </summary>
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromMinutes(15);
}
