using Stuar.IO.UI.Maps;

namespace Stuar.IO.Web.Maps;

/// <summary>
/// Datos del mapa de la costa en el formato que espera <c>js/coast-map.js</c>: textos ya preparados en castellano y
/// coordenadas compactas. El navegador los pide a la web, nunca directamente a la API ni a las fuentes.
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
    /// <param name="zonas">Si es <c>true</c>, incluye las zonas de producción de moluscos delimitadas.</param>
    private static async Task<IResult> GetFeaturesAsync(
        CoastMapDataSource source, HttpContext context, bool estado = false, bool estaciones = false,
        bool plataformas = false, bool prediccion = false, bool zonas = false, CancellationToken cancellationToken = default)
    {
        var layers = new CoastMapLayers(estado, estaciones, plataformas, prediccion, zonas);
        var data = await source.GetFeaturesAsync(layers, cancellationToken);
        if (data is null)
        {
            return TypedResults.Problem(title: "Datos del mapa no disponibles", statusCode: StatusCodes.Status502BadGateway);
        }

        // El estado y las medidas cambian a menudo: caché corta para no mostrar datos antiguos.
        context.Response.Headers.CacheControl = layers.ChangesOften ? "public, max-age=300" : "public, max-age=3600";
        return TypedResults.Ok(data);
    }
}
