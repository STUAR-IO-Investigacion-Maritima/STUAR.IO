namespace Stuar.IO.Contracts;

/// <summary>Rutas de la API compartidas por el servidor y los clientes (web y móvil).</summary>
public static class ApiRoutes
{
    public const string Base = "api/v1";

    public static class Rias
    {
        public const string Group = $"{Base}/rias";
        public static string ById(string id) => $"{Group}/{Uri.EscapeDataString(id)}";
    }

    public static class Observation
    {
        public const string Group = $"{Base}/observacion";
        public const string Platforms = $"{Group}/plataformas";
        public const string CoastalStations = $"{Group}/estaciones";
        public const string MusselRaftPolygonStatus = $"{Group}/poligonos-bateas";
    }

    public static class Forecast
    {
        public const string Group = $"{Base}/prediccion";
        public const string Point = $"{Group}/punto";

        public static string PointAt(double latitude, double longitude) =>
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Point}?lat={latitude}&lon={longitude}");
    }

    public static class Coast
    {
        public const string Group = $"{Base}/costa";
        public const string MusselRafts = $"{Group}/bateas";
        public const string ProductionZoneAreas = $"{Group}/zonas-produccion";
    }
}
