using System.Net.Http.Json;

namespace Stuar.IO.Api.Observation.MeteoGalicia;

/// <summary>Cliente de los servicios JSON de observación de MeteoGalicia (no requieren clave).</summary>
internal sealed class MeteoGaliciaClient(HttpClient http)
{
    public async Task<IReadOnlyList<MgStation>> GetStationsAsync(CancellationToken cancellationToken) =>
        (await http.GetFromJsonAsync<MgStationList>("listaEstacionsMeteo.action", cancellationToken))?.ListaEstacionsMeteo ?? [];

    public async Task<IReadOnlyList<MgLatest>> GetLatestAsync(IEnumerable<int> stationIds, CancellationToken cancellationToken)
    {
        var ids = string.Join(',', stationIds);
        if (ids.Length == 0)
        {
            return [];
        }

        return (await http.GetFromJsonAsync<MgLatestList>($"ultimos10minEstacionsMeteo.action?idEst={ids}", cancellationToken))
            ?.ListUltimos10min ?? [];
    }
}
