using Stuar.IO.UI.Maps;

namespace Stuar.IO.Web.Maps;

/// <summary>
/// Predicción de MeteoSIX de un punto, en el formato que espera <c>js/coast-map.js</c>: cada hora con sus textos ya
/// preparados, para que el navegador solo tenga que elegir la hora del plazo seleccionado.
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
        double lat, double lon, CoastMapDataSource source, HttpContext context, CancellationToken cancellationToken)
    {
        var data = await source.GetForecastAsync(lat, lon, cancellationToken);
        if (data is null)
        {
            return TypedResults.Problem(title: "Punto fuera de Galicia", statusCode: StatusCodes.Status400BadRequest);
        }

        // La API guarda cada punto una hora: el navegador puede reutilizarlo unos minutos.
        if (data.State == "ok")
        {
            context.Response.Headers.CacheControl = "public, max-age=600";
        }
        return TypedResults.Ok(data);
    }
}
