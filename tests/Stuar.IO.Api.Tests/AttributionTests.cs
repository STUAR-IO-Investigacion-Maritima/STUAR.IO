using Stuar.IO.Api.Geo;
using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Api.Tests;

public sealed class AttributionTests
{
    [Fact]
    public void CiteData_FollowsObservatorioCosteiroFormula()
    {
        var text = ObservatorioCosteiroAttribution.CiteData(
            ["temperatura del agua", "salinidad del agua", "Temperatura del agua", "velocidad del viento"],
            "Plataforma de Cortegada",
            new DateOnly(2026, 12, 22),
            new DateOnly(2026, 12, 23));

        Assert.Equal(
            "Los datos de temperatura del agua, salinidad del agua y velocidad del viento de la estación Plataforma de Cortegada, " +
            "entre las fechas 22/12/2026 y 23/12/2026 han sido cedidos gratuitamente por el Observatorio Costeiro da Xunta de Galicia " +
            "(www.observatoriocosteiro.gal) para su uso.",
            text);
    }

    [Fact]
    public void CiteData_DoesNotRepeatStationWord() =>
        Assert.StartsWith(
            "Los datos de temperatura del agua de la Estación de Rande,",
            ObservatorioCosteiroAttribution.CiteData(["temperatura del agua"], "Estación de Rande", new(2026, 12, 23), new(2026, 12, 23)));

    [Fact]
    public void SourcesStatement_NamesTheThreeRequiredSources() =>
        Assert.Equal("Fuentes: INTECMAR, DXCASCC-MeteoGalicia y CETMAR.", ObservatorioCosteiroAttribution.SourcesStatement);

    [Theory]
    [InlineData(517850.0, 4719483.0, 42.62758, -8.78231)]   // Plataforma de Cortegada
    [InlineData(528147.0, 4681858.0, 42.28843, -8.65859)]   // Estación de Rande
    public void UtmConverter_ConvertsZone29ToWgs84(double easting, double northing, double lat, double lon)
    {
        var (actualLat, actualLon) = UtmConverter.ToLatLon(easting, northing, zone: 29);

        Assert.Equal(lat, actualLat, 4);
        Assert.Equal(lon, actualLon, 4);
    }
}

public sealed class MeteoGaliciaAttributionTests
{
    [Fact]
    public void SourcesStatement_CitesMeteoGalicia() =>
        Assert.Equal(
            "Fuente: MeteoGalicia – Consellería de Medio Ambiente e Cambio Climático, Xunta de Galicia (www.meteogalicia.gal).",
            MeteoGaliciaAttribution.SourcesStatement);
}
