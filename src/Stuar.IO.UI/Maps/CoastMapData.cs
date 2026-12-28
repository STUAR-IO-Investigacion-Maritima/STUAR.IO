using System.Text.Json.Serialization;
using Stuar.IO.Contracts.Coast;
using Stuar.IO.Contracts.Observation;
using Stuar.IO.UI.Components.Shared;

namespace Stuar.IO.UI.Maps;

/// <summary>Elementos del mapa de la costa, en el formato que espera <c>js/coast-map.js</c>.</summary>
public sealed record CoastMapData(
    IReadOnlyList<CoastMapPoint> Points,
    IReadOnlyList<CoastMapArea> Areas,
    CoastMapStatusInfo? Status)
{
    /// <summary>Si se pidieron las estaciones, indica si se pudieron obtener.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? StationsAvailable { get; init; }

    /// <summary>Si se pidieron las plataformas: «ok», «notConfigured» (falta la clave) o «unavailable».</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Platforms { get; init; }

    /// <summary>Añade las plataformas del Observatorio Costeiro (boyas y estaciones océano-meteorológicas).</summary>
    public CoastMapData WithPlatforms(IReadOnlyList<PlatformDto>? platforms, string state) => this with
    {
        Points = platforms is null ? Points : [.. Points, .. platforms.Select(PlatformPoint)],
        Platforms = state,
    };

    private static CoastMapPoint PlatformPoint(PlatformDto platform)
    {
        var stale = MeasurementText.IsStale(platform.LastObservationUtc);
        var citation = MeasurementText.PlatformCitation(platform);
        return new CoastMapPoint(
            "Platform",
            platform.Name,
            platform.Latitude,
            platform.Longitude,
            string.IsNullOrWhiteSpace(platform.Note) ? [] : [platform.Note],
            null)
        {
            Subtitle = $"{platform.Municipality} · {platform.Province}",
            Time = platform.LastObservationUtc is { } last
                ? $"{(stale ? "Último dato" : "Actualizado")}: {LocalTime.Format(last)}"
                : "Sin datos recientes",
            Stale = stale,
            Sections = Sections(platform.Measurements),
            Link = $"#{MeasurementText.PlatformAnchor(platform.Id)}",
            // El Observatorio exige citar la estación, las variables y las fechas, y nombrar a las tres fuentes.
            Credit = $"{citation ?? $"Datos cedidos por el {ObservatorioCosteiroAttribution.ObservatorioName}."} {ObservatorioCosteiroAttribution.SourcesStatement}",
        };
    }

    private static List<CoastMapSection> Sections(IEnumerable<MeasurementDto> measurements) => measurements
        .GroupBy(m => m.Category)
        .Select(g => new CoastMapSection(
            MeasurementText.CategoryName(g.Key),
            g.Select(m => new[] { m.Title, MeasurementText.Value(m) }).ToList()))
        .ToList();

    /// <summary>
    /// Añade las zonas de producción de moluscos. Van antes que los polígonos de bateas para quedar por debajo de ellos.
    /// </summary>
    public CoastMapData WithProductionZones(ProductionZoneAreasDto zones) => this with
    {
        Areas = [.. zones.Zones.Select(ProductionZoneArea), .. Areas],
    };

    private static CoastMapArea ProductionZoneArea(ProductionZoneAreaDto zone) => new(
        "ProductionZone",
        zone.Name,
        zone.Rings.Select(r => r.Select(p => new[] { p.Latitude, p.Longitude }).ToList()).ToList(),
        [$"Zona {zone.Code} · {zone.Species}", zone.Limits, ProductionZoneAreaAttribution.Disclaimer],
        null)
    {
        Credit = $"Límites: {ProductionZoneAreaAttribution.OrderName} (BOE). Costa: {ProductionZoneAreaAttribution.CoastName}.",
    };

    /// <summary>Añade las estaciones meteorológicas (o marca que no están disponibles si es <c>null</c>).</summary>
    public CoastMapData WithStations(IReadOnlyList<WeatherStationDto>? stations) => this with
    {
        Points = stations is null ? Points : [.. Points, .. stations.Select(StationPoint)],
        StationsAvailable = stations is not null,
    };

    private static CoastMapPoint StationPoint(WeatherStationDto station)
    {
        var stale = MeasurementText.IsStale(station.LastObservationUtc);
        return new CoastMapPoint(
            "WeatherStation",
            station.Name,
            station.Latitude,
            station.Longitude,
            [],
            null)
        {
            Subtitle = $"{station.Municipality} · {station.Altitude.ToString("N0", LocalTime.Culture)} m de altitud · {station.RiaName}",
            Time = station.LastObservationUtc is { } last
                ? $"{(stale ? "Último dato" : "Actualizado")}: {LocalTime.Format(last)}"
                : "Sin datos recientes",
            Stale = stale,
            Sections = Sections(station.Measurements),
            Link = $"#{MeasurementText.StationAnchor(station.Id)}",
            Credit = MeteoGaliciaAttribution.ShortCredit,
        };
    }

    /// <summary>Página de gráficas de predicción de una batea (relativa a la base de la web).</summary>
    public static string RaftForecastPage(string registryNumber) => $"prediccion/batea/{Uri.EscapeDataString(registryNumber)}";

    /// <summary>Página de gráficas de predicción de un polígono de bateas (relativa a la base de la web).</summary>
    public static string PolygonForecastPage(string polygon) => $"prediccion/poligono/{Uri.EscapeDataString(polygon)}";

    public static CoastMapData From(MusselRaftsDto data, CoastMapStatus? status, bool forecastPages = false)
    {
        var areas = data.Polygons.Select(p =>
        {
            var polygonStatus = status?.ByPolygon.GetValueOrDefault(p.Name);
            var details = new List<string> { p.RaftCount switch
            {
                0 => "Sin bateas ocupadas",
                1 => "1 batea",
                _ => $"{p.RaftCount.ToString("N0", LocalTime.Culture)} bateas",
            } };
            if (status is { Available: true })
            {
                details.AddRange(HarvestStatusText.PolygonDetails(polygonStatus));
            }
            return new CoastMapArea(
                "MusselRaftPolygon",
                $"Polígono {p.Name}",
                p.Areas.Select(a => a.Select(c => new[] { c.Latitude, c.Longitude }).ToList()).ToList(),
                details,
                status is { Available: true } ? (polygonStatus?.Status ?? HarvestStatus.Unknown).ToString() : null)
            {
                Page = forecastPages ? PolygonForecastPage(p.Name) : null,
            };
        }).ToList();

        var points = data.Rafts.Select(r =>
        {
            var details = RaftDetails(r);
            string? raftStatus = null;
            if (status is { Available: true })
            {
                var polygonStatus = status.ByPolygon.GetValueOrDefault(r.Polygon);
                raftStatus = (polygonStatus?.Status ?? HarvestStatus.Unknown).ToString();
                details.Insert(0, $"Polígono {HarvestStatusText.Label(polygonStatus?.Status ?? HarvestStatus.Unknown).ToLowerInvariant()}");
            }
            return new CoastMapPoint("MusselRaft", r.Name, r.Latitude, r.Longitude, details, raftStatus)
            {
                Page = forecastPages ? RaftForecastPage(r.RegistryNumber) : null,
            };
        }).ToList();

        return new CoastMapData(points, areas, status?.Info);
    }

    private static List<string> RaftDetails(MusselRaftDto raft)
    {
        var details = new List<string>
        {
            $"Polígono {raft.Polygon} · cuadrícula {raft.Grid}",
            $"Nº de registro: {raft.RegistryNumber}",
        };
        if (raft.RegisteredPolygon is not null || raft.RegisteredGrid is not null)
        {
            details.Add($"En el registro figura en: {raft.RegisteredPolygon ?? raft.Polygon}, cuadrícula {raft.RegisteredGrid ?? raft.Grid}");
        }
        if (raft.PermitType is not null)
        {
            details.Add($"Título: {raft.PermitType}");
        }
        return details;
    }
}

/// <summary>Estado de los polígonos preparado para el mapa.</summary>
public sealed record CoastMapStatus(
    bool Available,
    IReadOnlyDictionary<string, MusselRaftPolygonStatusDto> ByPolygon,
    CoastMapStatusInfo Info)
{
    public static readonly CoastMapStatus Unavailable = new(
        false,
        new Dictionary<string, MusselRaftPolygonStatusDto>(),
        new CoastMapStatusInfo(false, null, IntecmarAttribution.Disclaimer));

    public static CoastMapStatus From(MusselRaftPolygonStatusesDto dto) => new(
        true,
        dto.Polygons.ToDictionary(p => p.Polygon, StringComparer.Ordinal),
        new CoastMapStatusInfo(true, LocalTime.Format(dto.UpdatedAt), IntecmarAttribution.Disclaimer));
}

/// <param name="Updated">Fecha y hora (peninsular) de la última actualización del INTECMAR.</param>
public sealed record CoastMapStatusInfo(bool Available, string? Updated, string Note);

public sealed record CoastMapPoint(
    string Kind, string Name, double Latitude, double Longitude, IReadOnlyList<string> Details, string? Status)
{
    // Campos solo de las estaciones meteorológicas; se omiten en las bateas para no engordar el JSON.

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Subtitle { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Time { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? Stale { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public IReadOnlyList<CoastMapSection>? Sections { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Link { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Credit { get; init; }

    /// <summary>Página de gráficas de predicción del elemento (solo en Predicción).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Page { get; init; }
}

/// <summary>Grupo de medidas (Aire, Viento…) como pares [variable, valor con unidad].</summary>
public sealed record CoastMapSection(string Title, IReadOnlyList<string[]> Rows);

/// <param name="Paths">Cada zona del área como lista de pares [latitud, longitud].</param>
public sealed record CoastMapArea(
    string Kind, string Name, IReadOnlyList<IReadOnlyList<double[]>> Paths, IReadOnlyList<string> Details, string? Status)
{
    /// <summary>Página de gráficas de predicción del polígono (solo en Predicción).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Page { get; init; }

    /// <summary>Cita de la fuente en la ficha (zonas de producción).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Credit { get; init; }
}
