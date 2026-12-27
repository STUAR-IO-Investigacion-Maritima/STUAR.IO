namespace Stuar.IO.Contracts.Coast;

/// <summary>Zona de producción de moluscos y su situación según el INTECMAR.</summary>
/// <param name="Code">Código de la zona, p. ej. «ARO-IX.2».</param>
/// <param name="Name">Nombre de la zona, p. ej. «Grove C2».</param>
/// <param name="Status">Abierta o cerrada (nunca parcial: eso solo se da al agregar zonas en un polígono).</param>
/// <param name="Toxins">Motivo del cierre tal como lo publica el INTECMAR: «PSP», «Lipofílicas», «ASP» o «Cautelar».</param>
/// <param name="StatusCode">Situación según la Orde do 14 de novembro de 1995 (p. ej. «B1», «C3», «D», «CC»).</param>
/// <param name="LastResolutionDate">Fecha de la última resolución de apertura o cierre.</param>
/// <param name="Exceptions">Especies con una situación distinta a la de la zona.</param>
public sealed record ProductionZoneDto(
    string Code,
    string Name,
    HarvestStatus Status,
    IReadOnlyList<string> Toxins,
    string? StatusCode,
    DateOnly? LastResolutionDate,
    IReadOnlyList<SpeciesExceptionDto> Exceptions);

/// <summary>Excepción al estado de una zona para una especie concreta.</summary>
public sealed record SpeciesExceptionDto(string Species, string? ScientificName, HarvestStatus Status);
