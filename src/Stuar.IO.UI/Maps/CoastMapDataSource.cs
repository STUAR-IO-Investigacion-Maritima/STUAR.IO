using System.Net;
using Microsoft.Extensions.Logging;
using Stuar.IO.Client;
using Stuar.IO.Contracts.Coast;
using Stuar.IO.Contracts.Forecast;
using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.UI.Maps;

/// <summary>Qué capas pide el mapa de la costa.</summary>
/// <param name="HarvestStatus">Estado de los polígonos según el INTECMAR (Observación).</param>
/// <param name="WeatherStations">Estaciones meteorológicas de la costa y sus medidas.</param>
/// <param name="Platforms">Plataformas (boyas) del Observatorio Costeiro.</param>
/// <param name="ForecastPages">Cada batea y polígono lleva la dirección de su página de gráficas (Predicción).</param>
/// <param name="ProductionZones">Zonas de producción de moluscos delimitadas (por ahora, GAL-09/06 de Carril).</param>
public sealed record CoastMapLayers(
    bool HarvestStatus, bool WeatherStations, bool Platforms, bool ForecastPages, bool ProductionZones = false)
{
    /// <summary>El estado y las medidas cambian a menudo: quien guarde los datos debe hacerlo poco tiempo.</summary>
    public bool ChangesOften => HarvestStatus || WeatherStations || Platforms;
}

/// <summary>
/// Prepara, a partir de la API de Stuar.io, los datos que pinta <c>js/coast-map.js</c>. La web los sirve por HTTP
/// (<c>/mapa/*.json</c>); la app los entrega directamente al mapa, sin servidor intermedio.
/// </summary>
public sealed class CoastMapDataSource(IStuarApiClient api, ILogger<CoastMapDataSource> logger)
{
    /// <summary>Elementos del mapa, o <c>null</c> si no se han podido obtener las bateas.</summary>
    public async Task<CoastMapData?> GetFeaturesAsync(CoastMapLayers layers, CancellationToken cancellationToken = default)
    {
        MusselRaftsDto rafts;
        try
        {
            rafts = await api.GetMusselRaftsAsync(cancellationToken);
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            logger.LogError(ex, "No se han podido obtener las bateas de la API.");
            return null;
        }

        CoastMapStatus? status = null;
        if (layers.HarvestStatus)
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
        if (layers.WeatherStations)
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
        if (layers.Platforms)
        {
            try
            {
                platforms = await api.GetPlatformsAsync(cancellationToken);
                platformsState = "ok";
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.ServiceUnavailable)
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

        ProductionZoneAreasDto? zones = null;
        if (layers.ProductionZones)
        {
            try
            {
                zones = await api.GetProductionZoneAreasAsync(cancellationToken);
            }
            catch (Exception ex) when (IsApiFailure(ex))
            {
                // Las bateas se muestran igualmente, sin las zonas.
                logger.LogError(ex, "No se han podido obtener las zonas de producción de la API.");
            }
        }

        var data = CoastMapData.From(rafts, status, layers.ForecastPages);
        if (zones is not null)
        {
            data = data.WithProductionZones(zones);
        }
        if (layers.WeatherStations)
        {
            data = data.WithStations(stations);
        }
        if (layers.Platforms)
        {
            data = data.WithPlatforms(platforms, platformsState!);
        }
        return data;
    }

    /// <summary>Predicción de MeteoSIX de un punto, o <c>null</c> si la API rechaza el punto (fuera de Galicia).</summary>
    public async Task<ForecastMapData?> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        try
        {
            return ForecastMapData.From(await api.GetPointForecastAsync(latitude, longitude, cancellationToken));
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.ServiceUnavailable)
        {
            // La API responde 503 mientras no se configure la clave de MeteoSIX.
            return ForecastMapData.WithState("notConfigured");
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.NotFound)
        {
            return ForecastMapData.WithState("noData");
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.BadRequest)
        {
            return null;
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            logger.LogError(ex, "No se ha podido obtener la predicción de MeteoSIX de la API.");
            return ForecastMapData.WithState("unavailable");
        }
    }

    private static bool IsApiFailure(Exception ex) =>
        ex is HttpRequestException or System.Text.Json.JsonException
            or TaskCanceledException { CancellationToken.IsCancellationRequested: false };
}
