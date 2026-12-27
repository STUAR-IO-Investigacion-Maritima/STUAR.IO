using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stuar.IO.Api.Observation.ObservatorioCosteiro;
using Stuar.IO.Client;
using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Api.Tests;

public sealed class PlatformEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private (WebApplicationFactory<Program> App, FakeUpstreamHandler Upstream) CreateApp(string? apiKey)
    {
        var upstream = new FakeUpstreamHandler("listadoactivas.json");
        var app = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ObservatorioCosteiro:ApiKey"] = apiKey }));
            builder.ConfigureTestServices(services =>
                services.AddHttpClient<ObservatorioCosteiroClient>().ConfigurePrimaryHttpMessageHandler(() => upstream));
        });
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
    public async Task GetPlatforms_MapsOnlyValidTenMinuteMeasurements()
    {
        var (app, upstream) = CreateApp("clave-de-prueba");

        var platforms = await CreateClient(app).GetPlatformsAsync();

        Assert.Equal(2, platforms.Count);
        var cortegada = platforms.Single(p => p.Id == 15001);
        Assert.Equal("Plataforma de Cortegada", cortegada.Name);
        Assert.Equal("Vilagarcía De Arousa", cortegada.Municipality);
        Assert.Equal(42.6276, cortegada.Latitude, 3);
        Assert.Equal(-8.7823, cortegada.Longitude, 3);

        // Se descartan: dato no válido (-9999 / código 9), dato horario, componente ADCP y código de validación 3.
        Assert.Equal(["TAU", "SAL", "VV"], cortegada.Measurements.Select(m => m.Code));
        Assert.Equal(MeasurementCategory.Water, cortegada.Measurements[0].Category);
        Assert.Equal("", cortegada.Measurements.Single(m => m.Code == "SAL").Unit);
        Assert.Equal(new DateTimeOffset(2026, 12, 23, 18, 20, 0, TimeSpan.Zero), cortegada.LastObservationUtc);

        Assert.Equal("clave-de-prueba", upstream.Requests.Single().Headers.GetValues("apikey").Single());
    }

    [Fact]
    public async Task GetPlatforms_StripsHtmlFromNotes()
    {
        var (app, _) = CreateApp("clave-de-prueba");

        var rande = (await CreateClient(app).GetPlatformsAsync()).Single(p => p.Id == 15100);

        Assert.Equal("La Estación de Rande no es una plataforma flotante y por lo tanto la profundidad de los equipos varía con la marea.", rande.Note);
        Assert.Empty(rande.Measurements);
        Assert.Null(rande.LastObservationUtc);
    }

    [Fact]
    public async Task GetPlatforms_WithoutApiKey_Returns503()
    {
        var (app, upstream) = CreateApp(apiKey: null);

        var response = await app.CreateClient().GetAsync("/api/v1/observacion/plataformas");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Empty(upstream.Requests);
    }
}
