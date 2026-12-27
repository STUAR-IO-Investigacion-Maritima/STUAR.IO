using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Stuar.IO.Api.Observation.MeteoGalicia;
using Stuar.IO.Client;
using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Api.Tests;

public sealed class CoastalStationEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Dictionary<string, string> Fixtures = new()
    {
        ["listaEstacionsMeteo.action"] = "meteogalicia-lista.json",
        ["ultimos10minEstacionsMeteo.action"] = "meteogalicia-ultimos10min.json",
    };

    private (WebApplicationFactory<Program> App, FakeUpstreamHandler Upstream) CreateApp(HttpStatusCode status = HttpStatusCode.OK)
    {
        var upstream = new FakeUpstreamHandler(Fixtures, status);
        var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddHttpClient<MeteoGaliciaClient>().ConfigurePrimaryHttpMessageHandler(() => upstream)));
        return (app, upstream);
    }

    private static IStuarApiClient CreateClient(WebApplicationFactory<Program> app)
    {
        var services = new ServiceCollection();
        services.AddStuarApiClient(app.Server.BaseAddress)
            .ConfigurePrimaryHttpMessageHandler(() => app.Server.CreateHandler());
        return services.BuildServiceProvider().GetRequiredService<IStuarApiClient>();
    }

    [Fact]
    public async Task GetCoastalStations_KeepsOnlyLowStationsNearRias_InRiaOrder()
    {
        var (app, upstream) = CreateApp();

        var stations = await CreateClient(app).GetCoastalStationsAsync();

        // Penedo do Galo (545 m) y Santiago (interior) quedan fuera. Vigo va antes que Camariñas en el catálogo de rías.
        Assert.Equal([10906, 10800], stations.Select(s => s.Id));
        Assert.Equal("vigo", stations[0].RiaId);
        Assert.Equal("Ría de Camariñas", stations[1].RiaName);
        Assert.Equal("Camariñas", stations[1].Municipality);

        // Solo se piden los datos 10-minutales de las estaciones seleccionadas.
        var latestRequest = upstream.Requests.Single(r => r.RequestUri!.AbsolutePath.EndsWith("ultimos10minEstacionsMeteo.action"));
        Assert.Equal("?idEst=10800,10906", latestRequest.RequestUri!.Query);
    }

    [Fact]
    public async Task GetCoastalStations_MapsValidMeasurementsWithSpanishTitles()
    {
        var (app, _) = CreateApp();

        var camarinas = (await CreateClient(app).GetCoastalStationsAsync()).Single(s => s.Id == 10800);

        // Se aceptan los códigos 1 y 5; se descartan el 9 (-9999), el 2 (sospechoso) y los parámetros no mostrados (BCN).
        Assert.Equal(["TA_AVG_1.5m", "VV_AVG_10m", "DV_AVG_10m"], camarinas.Measurements.Select(m => m.Code));

        var temperature = camarinas.Measurements[0];
        Assert.Equal("Temperatura del aire (1,5 m)", temperature.Title);
        Assert.Equal("°C", temperature.Unit);
        Assert.Equal(MeasurementCategory.Air, temperature.Category);
        Assert.Equal("°", camarinas.Measurements.Single(m => m.Code == "DV_AVG_10m").Unit);
        Assert.Equal(new DateTimeOffset(2026, 12, 23, 18, 40, 0, TimeSpan.Zero), camarinas.LastObservationUtc);
    }

    [Fact]
    public async Task GetCoastalStations_MapsWaterTemperatureAndRain()
    {
        var (app, _) = CreateApp();

        var cangas = (await CreateClient(app).GetCoastalStationsAsync()).Single(s => s.Id == 10906);

        Assert.Equal([MeasurementCategory.Water, MeasurementCategory.Rain], cangas.Measurements.Select(m => m.Category));
        Assert.Equal("L/m²", cangas.Measurements[1].Unit);
    }

    [Fact]
    public async Task GetCoastalStations_WhenSourceFails_Returns502()
    {
        var (app, _) = CreateApp(HttpStatusCode.InternalServerError);

        var response = await app.CreateClient().GetAsync("/api/v1/observacion/estaciones");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }
}
