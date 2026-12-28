using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Stuar.IO.Api.Geo;
using Stuar.IO.Api.Rias;
using Stuar.IO.Contracts.Observation;
using Stuar.IO.Contracts.Rias;

namespace Stuar.IO.Api.Observation.MeteoGalicia;

public interface ICoastalStationService
{
    Task<IReadOnlyList<WeatherStationDto>> GetCoastalStationsAsync(CancellationToken cancellationToken);

    /// <summary>Identificadores de las estaciones situadas junto a las rías, ordenados.</summary>
    Task<IReadOnlyList<int>> GetCoastalStationIdsAsync(CancellationToken cancellationToken);
}

/// <summary>Estaciones de MeteoGalicia situadas junto a las rías, con sus últimas medidas 10-minutales.</summary>
internal sealed class CoastalStationService(
    MeteoGaliciaClient client,
    IRiaRepository rias,
    IMemoryCache cache,
    IOptions<MeteoGaliciaOptions> options) : ICoastalStationService
{
    private const string StationsKey = "meteogalicia:estaciones-costa";
    private const string LatestKey = "meteogalicia:ultimos10min-costa";

    private static readonly TextInfo Spanish = CultureInfo.GetCultureInfo("es-ES").TextInfo;

    public async Task<IReadOnlyList<WeatherStationDto>> GetCoastalStationsAsync(CancellationToken cancellationToken)
    {
        var coastal = await GetCoastalCatalogueAsync(cancellationToken);

        var latest = await cache.GetOrCreateAsync(LatestKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = options.Value.CacheDuration;
            var data = await client.GetLatestAsync(coastal.Select(c => c.Station.IdEstacion), cancellationToken);
            return data.ToDictionary(d => d.IdEstacion);
        }) ?? [];

        var riaOrder = rias.GetAll().Select((r, i) => (r.Id, i)).ToDictionary(x => x.Id, x => x.i);

        return coastal
            .Select(c =>
            {
                var measurements = MeteoGaliciaMapper.ToMeasurements(latest.GetValueOrDefault(c.Station.IdEstacion));
                return new WeatherStationDto(
                    Id: c.Station.IdEstacion,
                    Name: c.Station.Estacion.Trim(),
                    Municipality: TitleCase(c.Station.Concello),
                    Province: c.Station.Provincia?.Trim() ?? "",
                    Latitude: c.Station.Lat,
                    Longitude: c.Station.Lon,
                    Altitude: c.Station.Altitude ?? 0,
                    RiaId: c.Ria.Id,
                    RiaName: c.Ria.Name,
                    DistanceToRiaKm: Math.Round(c.DistanceKm, 1),
                    LastObservationUtc: measurements.Count > 0 ? measurements[0].TimeUtc : null,
                    Measurements: measurements);
            })
            .OrderBy(s => riaOrder.GetValueOrDefault(s.RiaId, int.MaxValue))
            .ThenBy(s => s.DistanceToRiaKm)
            .ToList();
    }

    public async Task<IReadOnlyList<int>> GetCoastalStationIdsAsync(CancellationToken cancellationToken) =>
        [.. (await GetCoastalCatalogueAsync(cancellationToken)).Select(c => c.Station.IdEstacion).Order()];

    private async Task<List<(MgStation Station, RiaDto Ria, double DistanceKm)>> GetCoastalCatalogueAsync(CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(StationsKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = options.Value.StationListCacheDuration;
            var stations = await client.GetStationsAsync(cancellationToken);
            return SelectCoastal(stations, rias.GetAll(), options.Value);
        }) ?? [];

    /// <summary>Asigna cada estación a la ría más cercana y conserva las que están cerca y a poca altitud.</summary>
    internal static List<(MgStation Station, RiaDto Ria, double DistanceKm)> SelectCoastal(
        IEnumerable<MgStation> stations, IReadOnlyList<RiaDto> rias, MeteoGaliciaOptions options) =>
        stations
            .Where(s => (s.Altitude ?? 0) <= options.MaxAltitudeMeters)
            .Select(s =>
            {
                var nearest = rias
                    .Select(r => (Ria: r, Km: GeoDistance.Kilometres(s.Lat, s.Lon, r.Latitude, r.Longitude)))
                    .MinBy(x => x.Km);
                return (Station: s, nearest.Ria, DistanceKm: nearest.Km);
            })
            .Where(x => x.Ria is not null && x.DistanceKm <= options.MaxDistanceToRiaKm)
            .ToList();

    private static string TitleCase(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "" : Spanish.ToTitleCase(value.Trim().ToLowerInvariant());
}
