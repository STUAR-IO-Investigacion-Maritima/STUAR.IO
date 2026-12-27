using System.Text.Json;
using System.Text.Json.Serialization;

namespace Stuar.IO.Contracts;

/// <summary>Opciones JSON comunes para que servidor y clientes serialicen igual (enums como texto).</summary>
public static class StuarJson
{
    public static JsonSerializerOptions Options { get; } = Configure(new JsonSerializerOptions(JsonSerializerDefaults.Web));

    public static JsonSerializerOptions Configure(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
