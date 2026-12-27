using System.Text.Json;
using System.Text.Json.Serialization;

namespace Stuar.IO.Api.Forecast.MeteoSix;

// Respuesta GeoJSON de /getNumericForecastInfo. Todo es opcional: MeteoSIX devuelve «null» en los días y
// variables sin datos, y una excepción global o por punto cuando no puede responder.

internal sealed record MsFeatureCollection(
    [property: JsonPropertyName("features")] List<MsFeature>? Features,
    [property: JsonPropertyName("exception")] MsException? Exception);

internal sealed record MsFeature(
    [property: JsonPropertyName("properties")] MsProperties? Properties,
    [property: JsonPropertyName("exception")] MsException? Exception);

internal sealed record MsProperties(
    [property: JsonPropertyName("days")] List<MsDay>? Days,
    [property: JsonPropertyName("exception")] MsException? Exception);

internal sealed record MsDay(
    [property: JsonPropertyName("variables")] List<MsVariable>? Variables);

internal sealed record MsVariable(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("grid")] string? Grid,
    [property: JsonPropertyName("values")] List<MsValue>? Values);

/// <summary>
/// Un valor horario. Las variables escalares usan <c>value</c> (número o, en el estado del cielo, texto); el viento
/// usa <c>moduleValue</c> y <c>directionValue</c>. La hora llega con desfase abreviado («+01»), así que se lee como texto.
/// </summary>
internal sealed record MsValue(
    [property: JsonPropertyName("timeInstant")] string? TimeInstant,
    [property: JsonPropertyName("value")] JsonElement Value,
    [property: JsonPropertyName("moduleValue")] double? ModuleValue,
    [property: JsonPropertyName("directionValue")] double? DirectionValue);

internal sealed record MsException(
    [property: JsonPropertyName("code")] string? Code,
    [property: JsonPropertyName("message")] string? Message);
