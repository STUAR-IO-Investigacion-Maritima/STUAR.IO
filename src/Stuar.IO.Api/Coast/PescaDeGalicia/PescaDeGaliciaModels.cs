namespace Stuar.IO.Api.Coast.PescaDeGalicia;

// Respuestas GeoJSON del visor de cuadrículas. Las coordenadas llegan como cadenas en ETRS89 / UTM 29N (EPSG:25829).

internal sealed record PgGridCollection(List<PgGridFeature> Features);

internal sealed record PgGridFeature(PgPointGeometry Geometry, PgGridProperties Properties);

internal sealed record PgPointGeometry(double[] Coordinates);

internal sealed record PgGridProperties(
    string Poligono,
    string Cuadricula,
    bool Ocupada,
    bool? IsSolicitada,
    string? Nombre,
    string? NumRegistro,
    string? Subtipo,
    string? TipoPermiso,
    string? NombrePoligonoAdministrativa,
    string? CuadriculaAdministrativa);

internal sealed record PgPolygonCollection(List<PgPolygonFeature> Features);

internal sealed record PgPolygonFeature(PgPolygonGeometry Geometry, PgPolygonProperties Properties);

/// <summary>Geometría <c>Polygon</c>: anillos de puntos [x, y].</summary>
internal sealed record PgPolygonGeometry(string Type, double[][][] Coordinates);

internal sealed record PgPolygonProperties(string Poligono);
