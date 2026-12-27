using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Stuar.IO.Api.Forecast.MeteoSix;
using Stuar.IO.Api.Observation;
using Stuar.IO.Contracts;
using Stuar.IO.Contracts.Forecast;

namespace Stuar.IO.Api.Forecast;

internal static class ForecastEndpoints
{
    // Zona que cubren los modelos de MeteoSIX: Galicia y su costa, con margen.
    private const double MinLatitude = 41.5, MaxLatitude = 44.5, MinLongitude = -10.5, MaxLongitude = -6.5;

    public static IEndpointRouteBuilder MapForecastEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup(ApiRoutes.Forecast.Group).WithTags("Predicción")
            .MapGet("/punto", GetPointForecastAsync)
            .WithName("GetPointForecast")
            .WithSummary("Predicción numérica horaria de MeteoSIX (MeteoGalicia) para un punto de la costa: atmósfera, oleaje y agua.");
        return app;
    }

    private static async Task<Results<Ok<PointForecastDto>, ValidationProblem, ProblemHttpResult>> GetPointForecastAsync(
        double lat, double lon, IPointForecastService service, ILoggerFactory loggers, CancellationToken cancellationToken)
    {
        if (lat is < MinLatitude or > MaxLatitude || lon is < MinLongitude or > MaxLongitude)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["lat,lon"] = ["El punto debe estar en Galicia o en su costa."],
            });
        }

        var logger = loggers.CreateLogger(nameof(ForecastEndpoints));
        try
        {
            return TypedResults.Ok(await service.GetForecastAsync(lat, lon, cancellationToken));
        }
        catch (DataSourceNotConfiguredException ex)
        {
            logger.LogWarning("{Message}", ex.Message);
            return TypedResults.Problem(
                title: "Fuente de datos no configurada",
                detail: "El acceso a MeteoSIX no está configurado.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (MeteoSixException ex) when (!ex.IsInvalidKey)
        {
            return TypedResults.Problem(
                title: "Sin predicción",
                detail: "MeteoSIX no da predicción para este punto en este momento.",
                statusCode: StatusCodes.Status404NotFound);
        }
        catch (Exception ex) when (ex is MeteoSixException or HttpRequestException or JsonException
                                       or TaskCanceledException { CancellationToken.IsCancellationRequested: false })
        {
            logger.LogError(ex, "Error al consultar MeteoSIX.");
            return TypedResults.Problem(
                title: "Fuente de datos no disponible",
                detail: "No se ha podido consultar MeteoSIX.",
                statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
