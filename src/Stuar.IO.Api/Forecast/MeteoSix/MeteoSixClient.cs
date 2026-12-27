using System.Globalization;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace Stuar.IO.Api.Forecast.MeteoSix;

/// <summary>MeteoSIX no ha podido responder (punto fuera de la malla, sin datos, clave rechazada…).</summary>
public sealed class MeteoSixException(string? code, string? message)
    : Exception($"MeteoSIX ha devuelto la excepción {code ?? "?"}: {message ?? "sin detalle"}")
{
    /// <summary>Código de MeteoSIX: «005» clave no válida, «216» punto fuera de la zona con datos…</summary>
    public string? Code { get; } = code;

    public bool IsInvalidKey => Code == "005";
}

/// <summary>Cliente HTTP de la operación <c>/getNumericForecastInfo</c> de MeteoSIX.</summary>
internal sealed class MeteoSixClient(HttpClient http, IOptions<MeteoSixOptions> options)
{
    /// <summary>Predicción de las variables indicadas en un punto, desde ahora hasta el final del horizonte de cada modelo.</summary>
    /// <exception cref="MeteoSixException">MeteoSIX responde con una excepción global o para el punto.</exception>
    public async Task<MsFeature> GetForecastAsync(
        double latitude, double longitude, IEnumerable<string> variables, CancellationToken cancellationToken)
    {
        // MeteoSIX espera «longitud,latitud» con punto decimal. La clave va en la URL (así lo exige la API); los
        // registros de HttpClient de .NET ocultan la parte de consulta de las URL, así que no queda en los logs.
        var url = string.Create(CultureInfo.InvariantCulture,
            $"getNumericForecastInfo?coords={longitude:0.#####},{latitude:0.#####}&variables={string.Join(',', variables)}" +
            $"&lang=es&format=application/json&API_KEY={Uri.EscapeDataString(options.Value.ApiKey ?? "")}");

        using var response = await http.GetAsync(url, cancellationToken);
        var isJson = response.Content.Headers.ContentType?.MediaType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
        if (!isJson)
        {
            response.EnsureSuccessStatusCode();
            throw new HttpRequestException($"MeteoSIX ha respondido con un formato inesperado ({response.Content.Headers.ContentType}).");
        }

        // Las excepciones de MeteoSIX pueden llegar con cualquier estado HTTP: primero se mira el cuerpo.
        var collection = await response.Content.ReadFromJsonAsync<MsFeatureCollection>(cancellationToken);
        if (collection?.Exception is { } global)
        {
            throw new MeteoSixException(global.Code, global.Message);
        }
        response.EnsureSuccessStatusCode();

        var feature = collection?.Features?.FirstOrDefault()
            ?? throw new MeteoSixException(null, "La respuesta no contiene el punto pedido.");
        if ((feature.Exception ?? feature.Properties?.Exception) is { } local)
        {
            throw new MeteoSixException(local.Code, local.Message);
        }
        return feature;
    }
}
