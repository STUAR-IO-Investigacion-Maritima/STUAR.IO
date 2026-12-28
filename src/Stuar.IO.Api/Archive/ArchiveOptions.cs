using System.ComponentModel.DataAnnotations;

namespace Stuar.IO.Api.Archive;

/// <summary>
/// Histórico de datos de las fuentes (sección «Archive»): copias periódicas del estado de las zonas del INTECMAR y de
/// las medidas de las estaciones de MeteoGalicia, para poder estudiarlas más adelante (p. ej. relacionar la
/// meteorología con los cierres por biotoxinas).
/// </summary>
public sealed class ArchiveOptions
{
    public const string SectionName = "Archive";

    /// <summary>Activa la captura periódica. Desactivada por defecto (y en los tests).</summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Punto de conexión de Azure Blob Storage (p. ej. https://cuenta.blob.core.windows.net/). Se accede con la
    /// identidad administrada de la aplicación. Si está vacío, los datos se guardan en <see cref="LocalPath"/>.
    /// </summary>
    public Uri? BlobServiceUri { get; set; }

    /// <summary>Contenedor de Azure Blob Storage.</summary>
    [Required]
    public string Container { get; set; } = "historico";

    /// <summary>Carpeta local (relativa a la raíz de la aplicación) cuando no hay Blob Storage.</summary>
    [Required]
    public string LocalPath { get; set; } = "App_Data/historico";

    /// <summary>Cada cuánto se consulta el estado de las zonas del INTECMAR (solo se guarda si cambia).</summary>
    public TimeSpan IntecmarInterval { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Cada cuánto se consultan las últimas medidas 10-minutales de las estaciones (solo se guardan si cambian).
    /// Menos de 10 minutos para no perder ningún registro.
    /// </summary>
    public TimeSpan LatestInterval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>Hora (UTC) a partir de la cual se guarda cada día el resumen horario de las estaciones.</summary>
    public TimeSpan HourlyAfterUtc { get; set; } = TimeSpan.FromHours(2);

    /// <summary>Horas que abarca el resumen horario diario: más de 24 para cubrir algún día perdido.</summary>
    [Range(24, 72)]
    public int HourlyHours { get; set; } = 48;

    /// <summary>Estaciones por petición del resumen horario (el servicio es lento con muchas a la vez).</summary>
    [Range(1, 50)]
    public int HourlyBatchSize { get; set; } = 5;
}
