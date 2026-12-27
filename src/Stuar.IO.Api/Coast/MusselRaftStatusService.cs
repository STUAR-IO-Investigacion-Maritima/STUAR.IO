using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Stuar.IO.Api.Coast.Intecmar;
using Stuar.IO.Contracts.Coast;

namespace Stuar.IO.Api.Coast;

internal interface IMusselRaftStatusService
{
    /// <summary>Estado (abierto o cerrado por biotoxinas) de cada polígono de bateas.</summary>
    Task<MusselRaftPolygonStatusesDto> GetPolygonStatusesAsync(CancellationToken cancellationToken);
}

internal sealed class MusselRaftStatusService(
    IntecmarClient intecmar,
    IMusselRaftService rafts,
    IMemoryCache cache,
    IOptions<IntecmarOptions> options,
    ILogger<MusselRaftStatusService> logger) : IMusselRaftStatusService
{
    private const string CacheKey = "intecmar:estado-poligonos-bateas";

    public async Task<MusselRaftPolygonStatusesDto> GetPolygonStatusesAsync(CancellationToken cancellationToken) =>
        (await cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = options.Value.CacheDuration;
            var zones = await intecmar.GetFloatingFarmZonesAsync(cancellationToken);
            var polygons = (await rafts.GetMusselRaftsAsync(cancellationToken)).Polygons;

            var result = Build(zones, polygons);
            if (result.UnmatchedZones.Count > 0)
            {
                logger.LogWarning("Zonas del INTECMAR sin polígono de bateas: {Zones}.",
                    string.Join(", ", result.UnmatchedZones.Select(z => $"{z.Name} ({z.Code})")));
            }
            return result;
        }))!;

    internal static MusselRaftPolygonStatusesDto Build(IcEstadoZonasBiotoxinas source, IEnumerable<MusselRaftPolygonDto> polygons)
    {
        var zonesByPolygon = polygons
            .GroupBy(p => IntecmarZoneMatcher.Normalize(p.Name))
            .ToDictionary(g => g.Key, g => (Name: g.First().Name, Zones: new List<ProductionZoneDto>()));
        var unmatched = new List<ProductionZoneDto>();

        foreach (var zone in source.EstadoZonas.OrderBy(z => z.Nome, StringComparer.Ordinal))
        {
            var dto = ToDto(zone);
            var targets = IntecmarZoneMatcher.PolygonNamesFor(zone.Nome)
                .Select(IntecmarZoneMatcher.Normalize)
                .Where(zonesByPolygon.ContainsKey)
                .Distinct()
                .ToList();

            if (targets.Count == 0)
            {
                unmatched.Add(dto);
            }
            foreach (var target in targets)
            {
                zonesByPolygon[target].Zones.Add(dto);
            }
        }

        var statuses = zonesByPolygon.Values
            .Select(p => new MusselRaftPolygonStatusDto(p.Name, Aggregate(p.Zones), p.Zones))
            .OrderBy(p => p.Polygon, StringComparer.Ordinal)
            .ToList();

        return new MusselRaftPolygonStatusesDto(source.DataActualizacion, statuses, unmatched);
    }

    private static HarvestStatus Aggregate(IReadOnlyCollection<ProductionZoneDto> zones)
    {
        var known = zones.Where(z => z.Status != HarvestStatus.Unknown).ToList();
        if (known.Count == 0)
        {
            return HarvestStatus.Unknown;
        }
        if (known.All(z => z.Status == HarvestStatus.Open))
        {
            return HarvestStatus.Open;
        }
        return known.All(z => z.Status == HarvestStatus.Closed) ? HarvestStatus.Closed : HarvestStatus.PartiallyClosed;
    }

    private static ProductionZoneDto ToDto(IcEstadoZona zone) => new(
        zone.Codigo.Trim(),
        zone.Nome.Trim(),
        ParseStatus(zone.Estado),
        zone.Toxicidade?.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).ToList() ?? [],
        string.IsNullOrWhiteSpace(zone.EstadoDetalle) ? null : zone.EstadoDetalle.Trim(),
        zone.DataSituacionAdministrativa is { } date ? DateOnly.FromDateTime(date) : null,
        zone.Excepcions?
            .Where(e => !string.IsNullOrWhiteSpace(e.EspecieNomeVulgar) || !string.IsNullOrWhiteSpace(e.EspecieNomeCientifico))
            .Select(e => new SpeciesExceptionDto(
                (e.EspecieNomeVulgar ?? e.EspecieNomeCientifico)!.Trim(),
                e.EspecieNomeCientifico?.Trim(),
                ParseStatus(e.Estado)))
            .ToList() ?? []);

    private static HarvestStatus ParseStatus(string? value) => value?.Trim() switch
    {
        "Aberta" or "Aberto" => HarvestStatus.Open,
        "Pechada" or "Pechado" => HarvestStatus.Closed,
        _ => HarvestStatus.Unknown,
    };
}
