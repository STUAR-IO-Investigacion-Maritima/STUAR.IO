using System.Net;
using Stuar.IO.Client;
using Stuar.IO.Contracts.Forecast;

namespace Stuar.IO.Web.Maps;

/// <summary>
/// Predicción de MeteoSIX de un punto, en el formato que espera <c>wwwroot/js/coast-map.js</c>: cada hora con sus
/// textos ya preparados, para que el navegador solo tenga que elegir la hora del plazo seleccionado.
/// </summary>
internal static class ForecastMapEndpoints
{
    public const string ForecastPath = "/mapa/prediccion.json";

    public static IEndpointRouteBuilder MapForecastMapEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ForecastPath, GetForecastAsync).ExcludeFromDescription();
        return app;
    }

    private static async Task<IResult> GetForecastAsync(
        double lat, double lon, IStuarApiClient api, HttpContext context, ILogger<ForecastMapData> logger,
        CancellationToken cancellationToken)
    {
        PointForecastDto forecast;
        try
        {
            forecast = await api.GetPointForecastAsync(lat, lon, cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.ServiceUnavailable)
        {
            // La API responde 503 mientras no se configure la clave de MeteoSIX.
            return TypedResults.Ok(ForecastMapData.WithState("notConfigured"));
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.NotFound)
        {
            return TypedResults.Ok(ForecastMapData.WithState("noData"));
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.BadRequest)
        {
            return TypedResults.Problem(title: "Punto fuera de Galicia", statusCode: StatusCodes.Status400BadRequest);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException
                                       or TaskCanceledException { CancellationToken.IsCancellationRequested: false })
        {
            logger.LogError(ex, "No se ha podido obtener la predicción de MeteoSIX de la API.");
            return TypedResults.Ok(ForecastMapData.WithState("unavailable"));
        }

        // La API guarda cada punto una hora: el navegador puede reutilizarlo unos minutos.
        context.Response.Headers.CacheControl = "public, max-age=600";
        return TypedResults.Ok(ForecastMapData.From(forecast));
    }
}

/// <summary>Contenido de <c>/mapa/prediccion.json</c>.</summary>
/// <param name="State">«ok», «notConfigured» (falta la clave), «noData» (MeteoSIX no da predicción) o «unavailable».</param>
internal sealed record ForecastMapData(
    string State,
    IReadOnlyList<ForecastMapHour> Hours,
    IReadOnlyList<string> Notes,
    string? Models,
    string Credit,
    string Disclaimer)
{
    public static ForecastMapData WithState(string state) =>
        new(state, [], [], null, MeteoSixAttribution.ShortCredit, MeteoSixAttribution.Disclaimer);

    public static ForecastMapData From(PointForecastDto forecast)
    {
        var groups = Enum.GetValues<ForecastGroup>().Except(forecast.UnavailableGroups).ToList();
        var hours = forecast.Hours.Select(hour => new ForecastMapHour(
            hour.TimeUtc,
            ForecastText.Hour(hour.TimeUtc),
            groups.Select(g => new CoastMapSection(
                    ForecastText.GroupName(g),
                    ForecastText.Rows(g, hour) ?? [[ForecastText.NoForecastAtThisTime, "—"]]))
                .ToList())).ToList();

        return new ForecastMapData(
            hours.Count > 0 ? "ok" : "noData",
            hours,
            forecast.UnavailableGroups.Select(ForecastText.Unavailable).ToList(),
            forecast.Sources.Count > 0 ? ForecastText.Models(forecast.Sources) : null,
            MeteoSixAttribution.ShortCredit,
            MeteoSixAttribution.Disclaimer);
    }
}

/// <param name="Time">Hora prevista (UTC), con la que el navegador busca la del plazo elegido.</param>
/// <param name="Label">Hora local en texto, p. ej. «sáb 27 dic, 14:00».</param>
internal sealed record ForecastMapHour(DateTimeOffset Time, string Label, IReadOnlyList<CoastMapSection> Sections);
