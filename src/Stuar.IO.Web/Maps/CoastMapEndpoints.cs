using System.Text.Json.Serialization;
using Stuar.IO.Client;
using Stuar.IO.Contracts.Coast;
using Stuar.IO.Contracts.Observation;
using Stuar.IO.Web.Components.Shared;

namespace Stuar.IO.Web.Maps;

/// <summary>
/// Datos del mapa de la costa en el formato que espera <c>wwwroot/js/coast-map.js</c>: textos ya preparados en
/// castellano y coordenadas compactas. El navegador los pide a la web, nunca directamente a la API ni a las fuentes.
/// </summary>
internal static class CoastMapEndpoints
{
    public const string FeaturesPath = "/mapa/elementos.json";

    public static IEndpointRouteBuilder MapCoastMapEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(FeaturesPath, GetFeaturesAsync).ExcludeFromDescription();
        return app;
    }

    /// <param name="estado">Si es <c>true</c>, incluye el estado de los polígonos según el INTECMAR (Observación).</param>
    /// <param name="estaciones">Si es <c>true</c>, incluye las estaciones meteorológicas de la costa y sus medidas.</param>
    /// <param name="plataformas">Si es <c>true</c>, incluye las plataformas (boyas) del Observatorio Costeiro.</param>
    /// <param name="prediccion">Si es <c>true</c>, cada batea y polígono lleva la dirección de su página de gráficas.</param>
    private static async Task<IResult> GetFeaturesAsync(
        IStuarApiClient api, HttpContext context, ILogger<CoastMapData> logger, bool estado = false,
        bool estaciones = false, bool plataformas = false, bool prediccion = false, CancellationToken cancellationToken = default)
    {
        MusselRaftsDto rafts;
        try
        {
            rafts = await api.GetMusselRaftsAsync(cancellationToken);
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            logger.LogError(ex, "No se han podido obtener las bateas de la API.");
            return TypedResults.Problem(title: "Datos del mapa no disponibles", statusCode: StatusCodes.Status502BadGateway);
        }

        CoastMapStatus? status = null;
        if (estado)
        {
            try
            {
                status = CoastMapStatus.From(await api.GetMusselRaftPolygonStatusesAsync(cancellationToken));
            }
            catch (Exception ex) when (IsApiFailure(ex))
            {
                // Las bateas se muestran igualmente; el mapa avisa de que falta el estado.
                logger.LogError(ex, "No se ha podido obtener el estado de los polígonos de la API.");
                status = CoastMapStatus.Unavailable;
            }
        }

        IReadOnlyList<WeatherStationDto>? stations = null;
        if (estaciones)
        {
            try
            {
                stations = await api.GetCoastalStationsAsync(cancellationToken);
            }
            catch (Exception ex) when (IsApiFailure(ex))
            {
                logger.LogError(ex, "No se han podido obtener las estaciones meteorológicas de la API.");
            }
        }

        IReadOnlyList<PlatformDto>? platforms = null;
        string? platformsState = null;
        if (plataformas)
        {
            try
            {
                platforms = await api.GetPlatformsAsync(cancellationToken);
                platformsState = "ok";
            }
            catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
            {
                // La API responde 503 mientras no se configure la clave del Observatorio Costeiro.
                platformsState = "notConfigured";
            }
            catch (Exception ex) when (IsApiFailure(ex))
            {
                logger.LogError(ex, "No se han podido obtener las plataformas del Observatorio Costeiro de la API.");
                platformsState = "unavailable";
            }
        }

        // El estado y las medidas cambian a menudo: caché corta para no mostrar datos antiguos.
        context.Response.Headers.CacheControl = estado || estaciones || plataformas ? "public, max-age=300" : "public, max-age=3600";
        var data = CoastMapData.From(rafts, status, prediccion);
        if (estaciones)
        {
            data = data.WithStations(stations);
        }
        if (plataformas)
        {
            data = data.WithPlatforms(platforms, platformsState!);
        }
        return TypedResults.Ok(data);
    }

    private static bool IsApiFailure(Exception ex) =>
        ex is HttpRequestException or System.Text.Json.JsonException
            or TaskCanceledException { CancellationToken.IsCancellationRequested: false };
}

/// <summary>Contenido de <c>/mapa/elementos.json</c>.</summary>
internal sealed record CoastMapData(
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
internal sealed record CoastMapStatus(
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
internal sealed record CoastMapStatusInfo(bool Available, string? Updated, string Note);

internal sealed record CoastMapPoint(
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
internal sealed record CoastMapSection(string Title, IReadOnlyList<string[]> Rows);

/// <param name="Paths">Cada zona del área como lista de pares [latitud, longitud].</param>
internal sealed record CoastMapArea(
    string Kind, string Name, IReadOnlyList<IReadOnlyList<double[]>> Paths, IReadOnlyList<string> Details, string? Status)
{
    /// <summary>Página de gráficas de predicción del polígono (solo en Predicción).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Page { get; init; }
}
