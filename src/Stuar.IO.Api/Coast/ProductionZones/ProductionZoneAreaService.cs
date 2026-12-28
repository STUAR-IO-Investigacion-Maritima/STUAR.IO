using System.Text.Json;
using Stuar.IO.Contracts.Coast;

namespace Stuar.IO.Api.Coast.ProductionZones;

/// <summary>Zonas de producción de moluscos delimitadas (datos fijos generados con tools/zonas-produccion).</summary>
public interface IProductionZoneAreaService
{
    ProductionZoneAreasDto GetZones();
}

internal sealed class ProductionZoneAreaService : IProductionZoneAreaService
{
    // Los límites solo cambian con una nueva orden del BOE: se leen una vez del recurso incrustado.
    private static readonly Lazy<ProductionZoneAreasDto> Zones = new(Load);

    public ProductionZoneAreasDto GetZones() => Zones.Value;

    private static ProductionZoneAreasDto Load() => new(
    [
        new ProductionZoneAreaDto(
            "GAL-09/06",
            "Ensenadas de Rianxo y Vilagarcía y el estuario del río Ulla",
            "Zona interna delimitada por la línea imaginaria que une punta Chazo, punta Campelo y punta Sinas.",
            "Bivalvos",
            ReadRings("gal-09-06.json")),
    ]);

    private static IReadOnlyList<IReadOnlyList<GeoPointDto>> ReadRings(string fileName)
    {
        var assembly = typeof(ProductionZoneAreaService).Assembly;
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(fileName, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resource)!;
        var rings = JsonSerializer.Deserialize<double[][][]>(stream)
            ?? throw new InvalidOperationException($"El recurso {fileName} está vacío.");
        return rings.Select(r => (IReadOnlyList<GeoPointDto>)r.Select(p => new GeoPointDto(p[0], p[1])).ToList()).ToList();
    }
}
