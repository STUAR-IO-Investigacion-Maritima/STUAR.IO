using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Stuar.IO.Contracts;
using Stuar.IO.Contracts.Coast;

namespace Stuar.IO.Api.Coast;

internal static class CoastEndpoints
{
    public static IEndpointRouteBuilder MapCoastEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.Coast.Group).WithTags("Costa");

        group.MapGet("/bateas", GetMusselRaftsAsync)
            .WithName("GetMusselRafts")
            .WithSummary("Bateas de cultivo de mejillón y polígonos de bateas de Galicia (fuente: Pesca de Galicia, Consellería do Mar).");

        group.MapGet("/zonas-produccion", (ProductionZones.IProductionZoneAreaService service) => TypedResults.Ok(service.GetZones()))
            .WithName("GetProductionZoneAreas")
            .WithSummary("Zonas de producción de moluscos delimitadas según la Orden APA/827/2025 (costa de OpenStreetMap).");

        app.MapGet(ApiRoutes.Observation.MusselRaftPolygonStatus, GetPolygonStatusesAsync)
            .WithTags("Observación")
            .WithName("GetMusselRaftPolygonStatus")
            .WithSummary("Estado (abierto o cerrado por biotoxinas) de cada polígono de bateas, según el INTECMAR.");

        return app;
    }

    private static Task<Results<Ok<MusselRaftsDto>, ProblemHttpResult>> GetMusselRaftsAsync(
        IMusselRaftService service, ILoggerFactory loggers, CancellationToken cancellationToken) =>
        FromSource("Pesca de Galicia", loggers, () => service.GetMusselRaftsAsync(cancellationToken));

    private static Task<Results<Ok<MusselRaftPolygonStatusesDto>, ProblemHttpResult>> GetPolygonStatusesAsync(
        IMusselRaftStatusService service, ILoggerFactory loggers, CancellationToken cancellationToken) =>
        FromSource("el INTECMAR", loggers, () => service.GetPolygonStatusesAsync(cancellationToken));

    private static async Task<Results<Ok<T>, ProblemHttpResult>> FromSource<T>(
        string sourceName, ILoggerFactory loggers, Func<Task<T>> load)
    {
        try
        {
            return TypedResults.Ok(await load());
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
                                       or TaskCanceledException { CancellationToken.IsCancellationRequested: false })
        {
            loggers.CreateLogger(nameof(CoastEndpoints)).LogError(ex, "Error al consultar {Source}.", sourceName);
            return TypedResults.Problem(
                title: "Fuente de datos no disponible",
                detail: $"No se ha podido consultar {sourceName}.",
                statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
