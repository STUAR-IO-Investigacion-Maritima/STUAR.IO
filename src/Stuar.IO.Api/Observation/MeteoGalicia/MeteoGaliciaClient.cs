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

    /// <summary>Ruta relativa de las últimas medidas 10-minutales de las estaciones indicadas.</summary>
    public static string LatestPath(IEnumerable<int> stationIds) =>
        $"ultimos10minEstacionsMeteo.action?idEst={string.Join(',', stationIds)}";

    /// <summary>Ruta relativa de los datos horarios de las últimas <paramref name="hours"/> horas.</summary>
    public static string HourlyPath(IEnumerable<int> stationIds, int hours) =>
        $"ultimosHorariosEstacions.action?idEst={string.Join(',', stationIds)}&numHoras={hours}";

    /// <summary>Respuesta original, sin interpretar, de una ruta del servicio (para el histórico).</summary>
    public Task<string> GetJsonAsync(string path, CancellationToken cancellationToken) =>
        http.GetStringAsync(path, cancellationToken);
}
