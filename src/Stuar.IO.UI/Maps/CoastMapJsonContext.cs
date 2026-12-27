using System.Text.Json;
using System.Text.Json.Serialization;

namespace Stuar.IO.UI.Maps;

/// <summary>
/// Serialización de los datos del mapa cuando se entregan por interoperabilidad (app), con el mismo formato que los
/// <c>/mapa/*.json</c> de la web. Generada en compilación para que el recorte de la app no la rompa.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(CoastMapData))]
[JsonSerializable(typeof(ForecastMapData))]
internal sealed partial class CoastMapJsonContext : JsonSerializerContext;
