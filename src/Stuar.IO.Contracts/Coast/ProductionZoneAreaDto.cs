namespace Stuar.IO.Contracts.Coast;

/// <summary>Zonas de producción de moluscos con su delimitación, para dibujarlas en un mapa.</summary>
public sealed record ProductionZoneAreasDto(IReadOnlyList<ProductionZoneAreaDto> Zones);

/// <summary>Zona de producción de moluscos delimitada según el BOE.</summary>
/// <param name="Code">Código oficial, p. ej. «GAL-09/06».</param>
/// <param name="Name">Ubicación tal como la nombra la orden, p. ej. «Ensenadas de Rianxo y Vilagarcía y el estuario del río Ulla».</param>
/// <param name="Limits">Descripción oficial de los límites.</param>
/// <param name="Species">Especies a las que se refiere la zona, p. ej. «Bivalvos».</param>
/// <param name="Rings">Contorno de la zona (primer anillo) e islas excluidas (resto), en WGS84.</param>
public sealed record ProductionZoneAreaDto(
    string Code,
    string Name,
    string Limits,
    string Species,
    IReadOnlyList<IReadOnlyList<GeoPointDto>> Rings);
