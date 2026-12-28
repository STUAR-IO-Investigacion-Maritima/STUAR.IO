using System.Net.Http.Json;

namespace Stuar.IO.Api.Coast.Intecmar;

/// <summary>Cliente del servicio REST «Estado Zonas Produción» del INTECMAR.</summary>
internal sealed class IntecmarClient(HttpClient http)
{
    /// <summary>Grupo de especies «Cultivos en viveiros flotantes»: las bateas.</summary>
    public const string FloatingFarmsType = "BI_CV";

    public async Task<IcEstadoZonasBiotoxinas> GetFloatingFarmZonesAsync(CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<IcEstadoZonasBiotoxinas>($"EstadoZonasBiotoxinas?Tipo={FloatingFarmsType}", cancellationToken)
        ?? throw new HttpRequestException("El INTECMAR no ha devuelto el estado de las zonas.");

    /// <summary>Ruta del estado de todas las zonas de producción (todos los grupos de especies), para el histórico.</summary>
    public const string AllZonesPath = "EstadoZonasBiotoxinas";

    /// <summary>Respuesta original, sin interpretar, del estado de todas las zonas de producción.</summary>
    public Task<string> GetAllZonesJsonAsync(CancellationToken cancellationToken) =>
        http.GetStringAsync(AllZonesPath, cancellationToken);
}
