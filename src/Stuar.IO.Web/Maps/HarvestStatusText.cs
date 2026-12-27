using Stuar.IO.Contracts.Coast;
using Stuar.IO.Web.Components.Shared;

namespace Stuar.IO.Web.Maps;

/// <summary>Textos en castellano del estado de los polígonos de bateas.</summary>
internal static class HarvestStatusText
{
    public static string Label(HarvestStatus status) => status switch
    {
        HarvestStatus.Open => "Abierto",
        HarvestStatus.Closed => "Cerrado",
        HarvestStatus.PartiallyClosed => "Parcialmente cerrado",
        _ => "Sin datos del INTECMAR",
    };

    /// <summary>Líneas de la ficha de un polígono: estado general y, si tiene varias zonas, el de cada una.</summary>
    public static IEnumerable<string> PolygonDetails(MusselRaftPolygonStatusDto? polygon)
    {
        if (polygon is null || polygon.Zones.Count == 0)
        {
            yield return "Estado: sin datos del INTECMAR";
            yield break;
        }

        if (polygon.Zones.Count == 1)
        {
            var zone = polygon.Zones[0];
            yield return $"Estado: {ZoneStatus(zone, feminine: false)}";
            foreach (var line in ZoneExtras(zone))
            {
                yield return line;
            }
            yield break;
        }

        yield return $"Estado: {Label(polygon.Status).ToLowerInvariant()}";
        foreach (var zone in polygon.Zones)
        {
            var since = zone.LastResolutionDate is { } date ? $" desde el {LocalTime.Format(date)}" : "";
            yield return $"Zona {zone.Name}: {ZoneStatus(zone, feminine: true)}{since}";
        }
    }

    private static IEnumerable<string> ZoneExtras(ProductionZoneDto zone)
    {
        if (zone.LastResolutionDate is { } date)
        {
            yield return $"Última resolución: {LocalTime.Format(date)}";
        }
        foreach (var exception in zone.Exceptions)
        {
            yield return $"Excepción: {exception.Species} {(exception.Status == HarvestStatus.Open ? "abierta" : "cerrada")}";
        }
    }

    private static string ZoneStatus(ProductionZoneDto zone, bool feminine)
    {
        var open = feminine ? "abierta" : "abierto";
        var closed = feminine ? "cerrada" : "cerrado";
        return zone.Status switch
        {
            HarvestStatus.Open => open,
            HarvestStatus.Closed => $"{closed}{Reason(zone.Toxins)}",
            _ => "sin datos",
        };
    }

    /// <summary>Motivo del cierre: toxinas (PSP, lipofílicas, ASP) o cierre cautelar.</summary>
    private static string Reason(IReadOnlyList<string> toxins)
    {
        var names = toxins
            .Where(t => !t.Equals("Cautelar", StringComparison.OrdinalIgnoreCase))
            .Select(t => t.ToUpperInvariant() switch
            {
                "PSP" => "PSP (paralizantes)",
                "ASP" => "ASP (amnésicas)",
                "LIPOFÍLICAS" or "LIPOFILICAS" => "lipofílicas",
                _ => t,
            })
            .ToList();
        var precautionary = toxins.Any(t => t.Equals("Cautelar", StringComparison.OrdinalIgnoreCase));

        return (names.Count, precautionary) switch
        {
            (0, true) => " (cierre cautelar)",
            (0, false) => "",
            (_, var cautelar) => $" por toxinas {string.Join(" y ", names)}{(cautelar ? " (cautelar)" : "")}",
        };
    }
}
