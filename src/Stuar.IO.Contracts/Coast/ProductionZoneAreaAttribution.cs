namespace Stuar.IO.Contracts.Coast;

/// <summary>
/// Cita de la delimitación de las zonas de producción: los límites son los de la orden ministerial y la costa,
/// que la orden no publica, sale de OpenStreetMap (licencia ODbL, que obliga a citarla).
/// </summary>
public static class ProductionZoneAreaAttribution
{
    public const string OrderName = "Orden APA/827/2025";
    public const string OrderUrl = "https://www.boe.es/buscar/act.php?id=BOE-A-2025-15979";
    public const string CoastName = "© colaboradores de OpenStreetMap";
    public const string CoastUrl = "https://www.openstreetmap.org/copyright";

    /// <summary>Aviso: el contorno es orientativo.</summary>
    public const string Disclaimer =
        "Contorno orientativo: los límites oficiales son los de la orden; la línea de costa es la de OpenStreetMap.";
}
