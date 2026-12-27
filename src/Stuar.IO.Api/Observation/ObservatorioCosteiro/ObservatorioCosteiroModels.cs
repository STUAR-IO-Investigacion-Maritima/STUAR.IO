namespace Stuar.IO.Api.Observation.ObservatorioCosteiro;

// Modelos de la respuesta de /boias/listadoactivas. Solo se declaran los campos que se usan.

internal sealed record OcBoia(
    int Id,
    string Nome,
    string? Concello,
    string? Provincia,
    int? CodigoWM0,
    string? NotaHtmles,
    OcCoordenadas? Coordenadas,
    List<OcParametro>? Ultimasmedicions);

internal sealed record OcCoordenadas(double Lat, double Lng, string? TipoCoord);

internal sealed record OcParametro(
    int IdMedida,
    string CodigoParametro,
    string? DescricionParametroES,
    string? TituloWEs,
    string? Unidade,
    int? Precision,
    int? OrdeP,
    int? OrdeT,
    List<OcMedicion>? Medicions);

internal sealed record OcMedicion(
    DateTimeOffset Data,
    double Valor,
    int CodigoValidacion,
    int IdTipoIntervalo);
