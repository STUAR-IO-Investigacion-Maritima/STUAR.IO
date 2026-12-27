namespace Stuar.IO.Api.Coast.Intecmar;

// Respuesta de GET EstadoZonasBiotoxinas (documento «Servizo Estado Zonas Produción», INTECMAR, 2020).

internal sealed record IcEstadoZonasBiotoxinas(DateTimeOffset DataActualizacion, List<IcEstadoZona> EstadoZonas);

internal sealed record IcEstadoZona(
    string Tipo,
    string Codigo,
    string Nome,
    string Estado,
    List<string>? Toxicidade,
    string? EstadoDetalle,
    DateTime? DataSituacionAdministrativa,
    List<IcExcepcion>? Excepcions);

internal sealed record IcExcepcion(string? EspecieFao, string? EspecieNomeCientifico, string? EspecieNomeVulgar, string? Estado);
