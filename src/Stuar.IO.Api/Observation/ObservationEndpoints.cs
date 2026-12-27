using Microsoft.AspNetCore.Http.HttpResults;
using Stuar.IO.Api.Observation.MeteoGalicia;
using Stuar.IO.Contracts;
using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Api.Observation;

internal static class ObservationEndpoints
{
    public static IEndpointRouteBuilder MapObservationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.Observation.Group).WithTags("Observación");

        group.MapGet("/plataformas", (IPlatformService service, ILoggerFactory loggers, CancellationToken ct) =>
                FromSource("Observatorio Costeiro da Xunta de Galicia", loggers, () => service.GetPlatformsAsync(ct)))
            .WithName("GetPlatforms")
            .WithSummary("Últimas medidas válidas (10 minutales) de las plataformas océano-meteorológicas del Observatorio Costeiro da Xunta de Galicia.");

        group.MapGet("/estaciones", (ICoastalStationService service, ILoggerFactory loggers, CancellationToken ct) =>
                FromSource("MeteoGalicia", loggers, () => service.GetCoastalStationsAsync(ct)))
            .WithName("GetCoastalStations")
            .WithSummary("Últimas medidas válidas (10 minutales) de las estaciones meteorológicas de MeteoGalicia situadas junto a las rías.");

        return app;
    }

    private static async Task<Results<Ok<IReadOnlyList<T>>, ProblemHttpResult>> FromSource<T>(
        string sourceName, ILoggerFactory loggers, Func<Task<IReadOnlyList<T>>> load)
    {
        var logger = loggers.CreateLogger(nameof(ObservationEndpoints));
        try
        {
            return TypedResults.Ok(await load());
        }
        catch (DataSourceNotConfiguredException ex)
        {
            logger.LogWarning("{Message}", ex.Message);
            return TypedResults.Problem(
                title: "Fuente de datos no configurada",
                detail: $"El acceso a {sourceName} no está configurado.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or TaskCanceledException { CancellationToken.IsCancellationRequested: false })
        {
            logger.LogError(ex, "Error al consultar {Source}.", sourceName);
            return TypedResults.Problem(
                title: "Fuente de datos no disponible",
                detail: $"No se ha podido consultar {sourceName}.",
                statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
