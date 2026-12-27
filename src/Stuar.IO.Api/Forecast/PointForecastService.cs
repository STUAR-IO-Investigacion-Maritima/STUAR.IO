using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Stuar.IO.Api.Forecast.MeteoSix;
using Stuar.IO.Api.Observation;
using Stuar.IO.Contracts.Forecast;

namespace Stuar.IO.Api.Forecast;

public interface IPointForecastService
{
    /// <summary>Predicción horaria de MeteoSIX en el punto, redondeado a la malla de la caché.</summary>
    /// <exception cref="DataSourceNotConfiguredException">Falta la clave de MeteoSIX.</exception>
    /// <exception cref="MeteoSixException">MeteoSIX no da predicción para el punto.</exception>
    Task<PointForecastDto> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken);
}

/// <summary>
/// Predicción de MeteoSIX por punto, bajo demanda: se pide al pinchar un elemento del mapa, no para las miles de
/// bateas a la vez. Los puntos cercanos comparten caché.
/// </summary>
internal sealed class PointForecastService(
    MeteoSixClient client,
    IMemoryCache cache,
    IOptions<MeteoSixOptions> options,
    TimeProvider time,
    ILogger<PointForecastService> logger) : IPointForecastService
{
    public async Task<PointForecastDto> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.IsConfigured)
        {
            throw new DataSourceNotConfiguredException(
                $"Falta '{MeteoSixOptions.SectionName}:ApiKey'. Solicita una clave gratuita a MeteoGalicia y configúrala con user-secrets.");
        }

        var lat = Snap(latitude, settings.GridDegrees);
        var lon = Snap(longitude, settings.GridDegrees);
        var key = string.Create(CultureInfo.InvariantCulture, $"meteosix:{lat:0.#####},{lon:0.#####}");

        return await cache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = settings.CacheDuration;
            return await LoadAsync(lat, lon, cancellationToken);
        }) ?? throw new InvalidOperationException("La caché no ha devuelto la predicción.");
    }

    private async Task<PointForecastDto> LoadAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var groups = MeteoSixMapper.Variables.Keys.ToList();
        var requests = groups.Select(g => client.GetForecastAsync(latitude, longitude, MeteoSixMapper.Variables[g], cancellationToken)).ToList();
        try
        {
            await Task.WhenAll(requests);
        }
        catch
        {
            // Los fallos se revisan grupo a grupo a continuación.
        }

        var features = new List<MsFeature>();
        var unavailable = new List<ForecastGroup>();
        MeteoSixException? firstError = null;
        for (var i = 0; i < groups.Count; i++)
        {
            var request = requests[i];
            if (request.IsCompletedSuccessfully)
            {
                features.Add(request.Result);
                continue;
            }

            var error = request.Exception?.InnerException;
            if (error is MeteoSixException { IsInvalidKey: false } meteoSix)
            {
                // Lo normal: el punto queda fuera de la malla de ese modelo o no tiene datos ahora.
                logger.LogInformation("MeteoSIX no da {Group} en {Latitude},{Longitude}: {Message}",
                    groups[i], latitude, longitude, meteoSix.Message);
                firstError ??= meteoSix;
                unavailable.Add(groups[i]);
                continue;
            }

            // Clave rechazada, error de red o cancelación: falla la petición entera.
            await request;
        }

        if (features.Count == 0)
        {
            throw firstError ?? new MeteoSixException(null, "Sin predicción para el punto.");
        }

        var (hours, sources) = MeteoSixMapper.Merge(features, time.GetUtcNow());
        return new PointForecastDto(latitude, longitude, time.GetUtcNow(), hours, sources, unavailable);
    }

    private static double Snap(double value, double grid) => Math.Round(Math.Round(value / grid) * grid, 5);
}
