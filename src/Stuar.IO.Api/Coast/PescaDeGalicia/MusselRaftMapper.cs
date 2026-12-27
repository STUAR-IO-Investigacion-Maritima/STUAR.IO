using System.Globalization;
using Stuar.IO.Api.Geo;
using Stuar.IO.Contracts.Coast;

namespace Stuar.IO.Api.Coast.PescaDeGalicia;

/// <summary>Convierte las cuadrículas y polígonos del visor de Pesca de Galicia en bateas y polígonos de bateas.</summary>
internal static class MusselRaftMapper
{
    /// <summary>Huso UTM de las coordenadas del visor (ETRS89 / UTM 29N, EPSG:25829).</summary>
    private const int UtmZone = 29;

    private static readonly StringComparer SpanishOrder =
        StringComparer.Create(CultureInfo.GetCultureInfo("es-ES"), CompareOptions.IgnoreCase);

    public static MusselRaftsDto Map(
        IEnumerable<PgGridFeature> grids, IEnumerable<PgPolygonFeature> polygons, DateTimeOffset retrievedUtc)
    {
        var rafts = grids
            .Where(IsRaft)
            .Select(ToRaft)
            .OrderBy(r => r.Polygon, SpanishOrder)
            .ThenBy(r => int.TryParse(r.Grid, out var n) ? n : int.MaxValue)
            .ThenBy(r => r.Grid, StringComparer.Ordinal)
            .ToList();

        var raftsPerPolygon = rafts.CountBy(r => r.Polygon).ToDictionary(p => p.Key, p => p.Value);

        var raftPolygons = polygons
            .Where(p => string.Equals(p.Geometry.Type, "Polygon", StringComparison.OrdinalIgnoreCase)
                        && p.Geometry.Coordinates.Length > 0)
            .GroupBy(p => Clean(p.Properties.Poligono) ?? "")
            .Where(g => g.Key.Length > 0)
            .Select(g => new MusselRaftPolygonDto(
                g.Key,
                raftsPerPolygon.GetValueOrDefault(g.Key),
                g.Select(f => ToRing(f.Geometry.Coordinates[0])).ToList()))
            .OrderBy(p => p.Name, SpanishOrder)
            .ToList();

        return new MusselRaftsDto(raftPolygons, rafts, retrievedUtc);
    }

    /// <summary>
    /// Solo las cuadrículas ocupadas por una batea registrada. Se descartan las libres, las que están en trámite
    /// de otorgamiento y las ocupadas por otros tipos de viveros (líneas de cultivo, jaulas).
    /// </summary>
    private static bool IsRaft(PgGridFeature feature) =>
        feature.Properties.Ocupada
        && string.Equals(Clean(feature.Properties.Subtipo), "Batea", StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(feature.Properties.NumRegistro)
        && feature.Geometry.Coordinates.Length >= 2;

    private static MusselRaftDto ToRaft(PgGridFeature feature)
    {
        var p = feature.Properties;
        var polygon = Clean(p.Poligono) ?? "";
        var grid = Clean(p.Cuadricula) ?? "";
        var registeredPolygon = Clean(p.NombrePoligonoAdministrativa);
        var registeredGrid = Clean(p.CuadriculaAdministrativa);

        // La ubicación administrativa solo se informa cuando difiere de la física.
        var sameLocation = (registeredPolygon is null || registeredPolygon == polygon)
                           && (registeredGrid is null || registeredGrid == grid);
        var (lat, lon) = ToLatLon(feature.Geometry.Coordinates);
        var registryNumber = p.NumRegistro!.Trim();

        return new MusselRaftDto(
            registryNumber,
            Clean(p.Nombre) ?? registryNumber,
            polygon,
            grid,
            sameLocation ? null : registeredPolygon,
            sameLocation ? null : registeredGrid,
            Clean(p.TipoPermiso),
            lat,
            lon);
    }

    private static List<GeoPointDto> ToRing(double[][] ring) =>
        ring.Where(c => c.Length >= 2)
            .Select(c =>
            {
                var (lat, lon) = ToLatLon(c);
                return new GeoPointDto(lat, lon);
            })
            .ToList();

    private static (double Latitude, double Longitude) ToLatLon(double[] utm)
    {
        var (lat, lon) = UtmConverter.ToLatLon(utm[0], utm[1], UtmZone);
        return (Math.Round(lat, 6), Math.Round(lon, 6));
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
