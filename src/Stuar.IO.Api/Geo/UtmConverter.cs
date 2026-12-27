namespace Stuar.IO.Api.Geo;

/// <summary>Conversión de coordenadas UTM (ETRS89/GRS80, hemisferio norte) a latitud/longitud geográficas.</summary>
public static class UtmConverter
{
    private const double K0 = 0.9996;
    private const double A = 6378137.0;                 // semieje mayor GRS80
    private const double F = 1 / 298.257222101;         // achatamiento GRS80
    private const double E2 = F * (2 - F);
    private const double Ep2 = E2 / (1 - E2);

    public static (double Latitude, double Longitude) ToLatLon(double easting, double northing, int zone)
    {
        var x = easting - 500_000.0;
        var mu = northing / K0 / (A * (1 - E2 / 4 - 3 * E2 * E2 / 64 - 5 * E2 * E2 * E2 / 256));

        var e1 = (1 - Math.Sqrt(1 - E2)) / (1 + Math.Sqrt(1 - E2));
        var phi1 = mu
            + (3 * e1 / 2 - 27 * Math.Pow(e1, 3) / 32) * Math.Sin(2 * mu)
            + (21 * e1 * e1 / 16 - 55 * Math.Pow(e1, 4) / 32) * Math.Sin(4 * mu)
            + (151 * Math.Pow(e1, 3) / 96) * Math.Sin(6 * mu)
            + (1097 * Math.Pow(e1, 4) / 512) * Math.Sin(8 * mu);

        var sin = Math.Sin(phi1);
        var cos = Math.Cos(phi1);
        var tan = Math.Tan(phi1);
        var n1 = A / Math.Sqrt(1 - E2 * sin * sin);
        var t1 = tan * tan;
        var c1 = Ep2 * cos * cos;
        var r1 = A * (1 - E2) / Math.Pow(1 - E2 * sin * sin, 1.5);
        var d = x / (n1 * K0);

        var lat = phi1 - n1 * tan / r1 * (
            d * d / 2
            - (5 + 3 * t1 + 10 * c1 - 4 * c1 * c1 - 9 * Ep2) * Math.Pow(d, 4) / 24
            + (61 + 90 * t1 + 298 * c1 + 45 * t1 * t1 - 252 * Ep2 - 3 * c1 * c1) * Math.Pow(d, 6) / 720);

        var lon = (d
            - (1 + 2 * t1 + c1) * Math.Pow(d, 3) / 6
            + (5 - 2 * c1 + 28 * t1 - 3 * c1 * c1 + 8 * Ep2 + 24 * t1 * t1) * Math.Pow(d, 5) / 120) / cos;

        var centralMeridian = zone * 6 - 183;
        return (lat * 180 / Math.PI, centralMeridian + lon * 180 / Math.PI);
    }
}
