using System.Net;
using System.Net.Http.Json;
using Stuar.IO.Contracts;
using Stuar.IO.Contracts.Coast;
using Stuar.IO.Contracts.Forecast;
using Stuar.IO.Contracts.Observation;
using Stuar.IO.Contracts.Rias;

namespace Stuar.IO.Client;

internal sealed class StuarApiClient(HttpClient http) : IStuarApiClient
{
    public async Task<IReadOnlyList<RiaDto>> GetRiasAsync(CancellationToken cancellationToken = default) =>
        await http.GetFromJsonAsync<List<RiaDto>>(ApiRoutes.Rias.Group, StuarJson.Options, cancellationToken) ?? [];

    public async Task<RiaDto?> GetRiaAsync(string id, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync(ApiRoutes.Rias.ById(id), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RiaDto>(StuarJson.Options, cancellationToken);
    }

    public async Task<IReadOnlyList<PlatformDto>> GetPlatformsAsync(CancellationToken cancellationToken = default) =>
        await http.GetFromJsonAsync<List<PlatformDto>>(ApiRoutes.Observation.Platforms, StuarJson.Options, cancellationToken) ?? [];

    public async Task<IReadOnlyList<WeatherStationDto>> GetCoastalStationsAsync(CancellationToken cancellationToken = default) =>
        await http.GetFromJsonAsync<List<WeatherStationDto>>(ApiRoutes.Observation.CoastalStations, StuarJson.Options, cancellationToken) ?? [];

    public async Task<MusselRaftsDto> GetMusselRaftsAsync(CancellationToken cancellationToken = default) =>
        await http.GetFromJsonAsync<MusselRaftsDto>(ApiRoutes.Coast.MusselRafts, StuarJson.Options, cancellationToken)
        ?? throw new HttpRequestException("La API no ha devuelto datos de bateas.");

    public async Task<ProductionZoneAreasDto> GetProductionZoneAreasAsync(CancellationToken cancellationToken = default) =>
        await http.GetFromJsonAsync<ProductionZoneAreasDto>(ApiRoutes.Coast.ProductionZoneAreas, StuarJson.Options, cancellationToken)
        ?? throw new HttpRequestException("La API no ha devuelto las zonas de producción.");

    public async Task<MusselRaftPolygonStatusesDto> GetMusselRaftPolygonStatusesAsync(CancellationToken cancellationToken = default) =>
        await http.GetFromJsonAsync<MusselRaftPolygonStatusesDto>(ApiRoutes.Observation.MusselRaftPolygonStatus, StuarJson.Options, cancellationToken)
        ?? throw new HttpRequestException("La API no ha devuelto el estado de los polígonos.");

    public async Task<PointForecastDto> GetPointForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
        await http.GetFromJsonAsync<PointForecastDto>(ApiRoutes.Forecast.PointAt(latitude, longitude), StuarJson.Options, cancellationToken)
        ?? throw new HttpRequestException("La API no ha devuelto la predicción.");
}
