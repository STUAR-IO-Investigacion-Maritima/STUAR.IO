using System.Net.Http.Json;

namespace Stuar.IO.Api.Observation.ObservatorioCosteiro;

/// <summary>Cliente HTTP de la API de plataformas del Observatorio Costeiro.</summary>
internal sealed class ObservatorioCosteiroClient(HttpClient http)
{
    public async Task<IReadOnlyList<OcBoia>> GetActivePlatformsAsync(CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<List<OcBoia>>("boias/listadoactivas", cancellationToken) ?? [];
}
