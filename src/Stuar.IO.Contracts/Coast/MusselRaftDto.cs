namespace Stuar.IO.Contracts.Coast;

/// <summary>
/// Batea de cultivo de mejillón situada en una cuadrícula de un polígono de bateas.
/// </summary>
/// <param name="RegistryNumber">Número del Rexistro de establecementos de acuicultura (REXEAC), p. ej. «RA00015».</param>
/// <param name="Name">Nombre de la batea.</param>
/// <param name="Polygon">Polígono donde se encuentra, p. ej. «Cangas A».</param>
/// <param name="Grid">Cuadrícula del polígono donde se encuentra.</param>
/// <param name="RegisteredPolygon">Polígono que figura en el registro, solo si difiere de la ubicación física.</param>
/// <param name="RegisteredGrid">Cuadrícula que figura en el registro, solo si difiere de la ubicación física.</param>
/// <param name="PermitType">Título habilitante, p. ej. «Concesión (10 anos)».</param>
public sealed record MusselRaftDto(
    string RegistryNumber,
    string Name,
    string Polygon,
    string Grid,
    string? RegisteredPolygon,
    string? RegisteredGrid,
    string? PermitType,
    double Latitude,
    double Longitude);
