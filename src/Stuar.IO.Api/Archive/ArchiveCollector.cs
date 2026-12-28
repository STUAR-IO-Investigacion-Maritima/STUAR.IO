using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Stuar.IO.Api.Coast.Intecmar;
using Stuar.IO.Api.Observation.MeteoGalicia;

namespace Stuar.IO.Api.Archive;

/// <summary>
/// Captura los datos de las fuentes y los añade al histórico. Cada fichero es JSON por líneas (un registro por línea)
/// y contiene un día (UTC). Cada registro guarda la respuesta original de la fuente, sin interpretar:
/// <c>{"capturedUtc": "...", "source": "...", "sha256": "...", "data": {...}}</c>.
/// </summary>
/// <remarks>
/// Rutas:
/// <list type="bullet">
/// <item><c>intecmar/estado-zonas/AAAA/MM/AAAA-MM-DD.jsonl</c>: estado de todas las zonas de producción. Se guarda
/// la primera consulta de cada día y, después, solo cuando el estado cambia.</item>
/// <item><c>meteogalicia/10min/AAAA/MM/AAAA-MM-DD.jsonl</c>: últimas medidas 10-minutales de las estaciones junto a
/// las rías, cada vez que cambian.</item>
/// <item><c>meteogalicia/horarios/AAAA/MM/AAAA-MM-DD.jsonl</c>: una vez al día, los datos horarios de las últimas
/// horas, que permiten rellenar huecos (no incluyen la velocidad media del viento).</item>
/// </list>
/// </remarks>
internal sealed class ArchiveCollector(
    IArchiveStore store,
    IServiceScopeFactory scopes,
    IOptions<ArchiveOptions> options,
    IOptions<IntecmarOptions> intecmarOptions,
    IOptions<MeteoGaliciaOptions> meteoGaliciaOptions,
    TimeProvider time,
    ILogger<ArchiveCollector> logger)
{
    /// <summary>Huella de lo último guardado en cada fichero, para no repetir datos sin cambios.</summary>
    private readonly ConcurrentDictionary<string, string?> lastHashByPath = new();

    /// <summary>Guarda el estado de las zonas del INTECMAR si ha cambiado. Devuelve true si se ha guardado.</summary>
    public async Task<bool> CaptureIntecmarAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var client = scope.ServiceProvider.GetRequiredService<IntecmarClient>();
        var json = await client.GetAllZonesJsonAsync(cancellationToken);
        var source = new Uri(intecmarOptions.Value.BaseUrl, IntecmarClient.AllZonesPath).ToString();
        return await AppendIfChangedAsync(DailyPath("intecmar/estado-zonas"), source, json, cancellationToken);
    }

    /// <summary>Guarda las últimas medidas 10-minutales de las estaciones si han cambiado.</summary>
    public async Task<bool> CaptureLatestMeasurementsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var ids = await scope.ServiceProvider.GetRequiredService<ICoastalStationService>().GetCoastalStationIdsAsync(cancellationToken);
        if (ids.Count == 0)
        {
            return false;
        }
        var path = MeteoGaliciaClient.LatestPath(ids);
        var json = await scope.ServiceProvider.GetRequiredService<MeteoGaliciaClient>().GetJsonAsync(path, cancellationToken);
        return await AppendIfChangedAsync(DailyPath("meteogalicia/10min"), MeteoGaliciaSource(path), json, cancellationToken);
    }

    /// <summary>
    /// Guarda una vez al día (a partir de <see cref="ArchiveOptions.HourlyAfterUtc"/>) los datos horarios de las
    /// estaciones. Devuelve true si se han guardado ahora.
    /// </summary>
    public async Task<bool> CaptureHourlyIfDueAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var now = time.GetUtcNow();
        var file = DailyPath("meteogalicia/horarios");
        if (now.TimeOfDay < settings.HourlyAfterUtc || await store.ExistsAsync(file, cancellationToken))
        {
            return false;
        }

        using var scope = scopes.CreateScope();
        var ids = await scope.ServiceProvider.GetRequiredService<ICoastalStationService>().GetCoastalStationIdsAsync(cancellationToken);
        var client = scope.ServiceProvider.GetRequiredService<MeteoGaliciaClient>();

        // Se descargan todos los lotes antes de escribir: o el día queda completo, o se reintenta en la próxima vuelta.
        var records = new List<string>();
        foreach (var batch in ids.Chunk(settings.HourlyBatchSize))
        {
            var path = MeteoGaliciaClient.HourlyPath(batch, settings.HourlyHours);
            var json = await client.GetJsonAsync(path, cancellationToken);
            records.Add(Record(now, MeteoGaliciaSource(path), json, out _));
        }
        foreach (var record in records)
        {
            await store.AppendLineAsync(file, record, cancellationToken);
        }
        logger.LogInformation("Histórico: datos horarios de {Count} estaciones guardados en {Path}.", ids.Count, file);
        return records.Count > 0;
    }

    private async Task<bool> AppendIfChangedAsync(string path, string source, string json, CancellationToken cancellationToken)
    {
        var record = Record(time.GetUtcNow(), source, json, out var hash);

        if (!lastHashByPath.TryGetValue(path, out var lastHash))
        {
            // Tras un reinicio, la huella sale del último registro guardado en el fichero del día.
            lastHash = HashOf(await store.ReadLastLineAsync(path, cancellationToken));
        }
        if (lastHash == hash)
        {
            lastHashByPath[path] = hash;
            return false;
        }

        await store.AppendLineAsync(path, record, cancellationToken);
        lastHashByPath[path] = hash;
        return true;
    }

    /// <summary>Registro de una línea con la respuesta original compactada.</summary>
    private static string Record(DateTimeOffset capturedUtc, string source, string json, out string hash)
    {
        // Validar y compactar la respuesta: así cada registro ocupa una línea y la huella no depende de los espacios.
        var data = JsonNode.Parse(json) ?? throw new JsonException("La fuente ha devuelto un JSON vacío.");
        var compact = data.ToJsonString();
        hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(compact)));

        var record = new JsonObject
        {
            ["capturedUtc"] = capturedUtc.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            ["source"] = source,
            ["sha256"] = hash,
            ["data"] = data,
        };
        return record.ToJsonString();
    }

    private static string? HashOf(string? line)
    {
        if (line is null)
        {
            return null;
        }
        try
        {
            return JsonNode.Parse(line)?["sha256"]?.GetValue<string>();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private string MeteoGaliciaSource(string path) => new Uri(meteoGaliciaOptions.Value.BaseUrl, path).ToString();

    private string DailyPath(string prefix)
    {
        var day = time.GetUtcNow().UtcDateTime;
        return string.Create(CultureInfo.InvariantCulture, $"{prefix}/{day:yyyy}/{day:MM}/{day:yyyy-MM-dd}.jsonl");
    }
}
