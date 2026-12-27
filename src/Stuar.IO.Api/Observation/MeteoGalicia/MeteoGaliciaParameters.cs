using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Api.Observation.MeteoGalicia;

/// <summary>
/// Parámetros 10-minutales de MeteoGalicia que se muestran, con su nombre en castellano
/// (la fuente los publica en gallego). Formato del código: abreviatura_función_altura.
/// </summary>
internal static class MeteoGaliciaParameters
{
    internal sealed record Definition(string Variable, string Title, MeasurementCategory Category, int Decimals, int Order);

    private static readonly Dictionary<string, Definition> Definitions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TA_AVG_1.5m"] = new("temperatura del aire", "Temperatura del aire (1,5 m)", MeasurementCategory.Air, 1, 10),
        ["TO_AVG_1.5m"] = new("temperatura de rocío", "Temperatura de rocío (1,5 m)", MeasurementCategory.Air, 1, 11),
        ["HR_AVG_1.5m"] = new("humedad relativa", "Humedad relativa (1,5 m)", MeasurementCategory.Air, 0, 12),
        ["PRED_AVG_1.5m"] = new("presión reducida al nivel del mar", "Presión reducida al nivel del mar", MeasurementCategory.Air, 1, 13),
        ["VB_AVG_10m"] = new("visibilidad", "Visibilidad media", MeasurementCategory.Air, 0, 14),

        ["VV_AVG_10m"] = new("velocidad del viento", "Velocidad del viento (10 m)", MeasurementCategory.Wind, 1, 20),
        ["VV_RACHA_10m"] = new("racha de viento", "Racha (10 m)", MeasurementCategory.Wind, 1, 21),
        ["DV_AVG_10m"] = new("dirección del viento", "Dirección del viento (10 m)", MeasurementCategory.Wind, 0, 22),
        ["DV_CONDICION_10m"] = new("dirección de la racha", "Dirección de la racha (10 m)", MeasurementCategory.Wind, 0, 23),
        ["VV_AVG_2m"] = new("velocidad del viento", "Velocidad del viento (2 m)", MeasurementCategory.Wind, 1, 24),
        ["VV_RACHA_2m"] = new("racha de viento", "Racha (2 m)", MeasurementCategory.Wind, 1, 25),
        ["DV_AVG_2m"] = new("dirección del viento", "Dirección del viento (2 m)", MeasurementCategory.Wind, 0, 26),
        ["DV_CONDICION_2m"] = new("dirección de la racha", "Dirección de la racha (2 m)", MeasurementCategory.Wind, 0, 27),

        ["PP_SUM_1.5m"] = new("precipitación", "Precipitación (últimos 10 min)", MeasurementCategory.Rain, 1, 30),

        ["RS_AVG_1.5m"] = new("radiación solar global", "Radiación solar global", MeasurementCategory.Radiation, 0, 40),
        ["BIO_AVG_1.5m"] = new("radiación ultravioleta", "Radiación ultravioleta", MeasurementCategory.Radiation, 1, 41),

        ["TSA_AVG_-1m"] = new("temperatura superficial del agua", "Temperatura superficial del agua (1 m)", MeasurementCategory.Water, 1, 1),
    };

    public static Definition? Find(string code) => Definitions.GetValueOrDefault(code);
}
