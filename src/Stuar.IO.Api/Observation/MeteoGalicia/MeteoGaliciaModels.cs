namespace Stuar.IO.Api.Observation.MeteoGalicia;

// Modelos de listaEstacionsMeteo.action y ultimos10minEstacionsMeteo.action. Solo los campos usados.

internal sealed record MgStationList(List<MgStation>? ListaEstacionsMeteo);

internal sealed record MgStation(
    int IdEstacion,
    string Estacion,
    string? Concello,
    string? Provincia,
    double Lat,
    double Lon,
    double? Altitude);

internal sealed record MgLatestList(List<MgLatest>? ListUltimos10min);

internal sealed record MgLatest(
    int IdEstacion,
    string? Estacion,
    DateTime InstanteLecturaUTC,
    List<MgMeasure>? ListaMedidas);

internal sealed record MgMeasure(
    string CodigoParametro,
    string? NomeParametro,
    string? Unidade,
    double Valor,
    int LnCodigoValidacion);
