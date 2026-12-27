using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Stuar.IO.Api.Coast;
using Stuar.IO.Api.Coast.Intecmar;
using Stuar.IO.Api.Coast.PescaDeGalicia;
using Stuar.IO.Client;
using Stuar.IO.Contracts;
using Stuar.IO.Contracts.Coast;

namespace Stuar.IO.Api.Tests;

public sealed class MusselRaftStatusTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("Cangas A", "Cangas A")]
    [InlineData("A Pobra B", "Caramiñal B")]
    [InlineData("A Pobra E.1", "Caramiñal E")]
    [InlineData("Grove C2", "O Grove C")]
    [InlineData("Grove A", "O Grove A")]
    [InlineData("Bueu A1", "Bueu A")]
    [InlineData("Vilagarcía B2", "Vilagarcía B")]
    [InlineData("Cambados C (Norte)", "Cambados C")]
    [InlineData("Grove B (F) (Ostra)", "O Grove F")]
    [InlineData("Sada 1", "Sada 1")]
    public void Matcher_MapsIntecmarNamesToPolygons(string zone, string polygon) =>
        Assert.Contains(polygon, IntecmarZoneMatcher.PolygonNamesFor(zone));

    [Fact]
    public void Matcher_SplitsZoneCoveringTwoPolygons() =>
        Assert.Equal(["Cambados A", "Cambados E"], IntecmarZoneMatcher.PolygonNamesFor("Cambados A2, E"));

    [Fact]
    public void Matcher_NormalizesAccentsCaseAndSpaces() =>
        Assert.Equal(IntecmarZoneMatcher.Normalize("Caramiñal  A"), IntecmarZoneMatcher.Normalize("caraminal a"));

    [Fact]
    public void Build_AggregatesSubzonesIntoPolygonStatus()
    {
        var source = new IcEstadoZonasBiotoxinas(DateTimeOffset.Parse("2026-12-24T08:49:00+01:00"),
        [
            Zone("PON-II.3", "Bueu A1", "Aberta"),
            Zone("PON-II.2", "Bueu A2", "Pechada", "Lipofílicas"),
            Zone("ARO-IX.1", "Grove C1", "Aberta"),
            Zone("ARO-IX.2", "Grove C2", "Aberta"),
            Zone("ARO-IV.2.1", "A Pobra E.1", "Pechada", "PSP"),
            Zone("ARO-IV.2.2", "A Pobra E.2", "Pechada", "Cautelar"),
            Zone("ARO-VI.1", "Cambados A2, E", "Aberta"),
        ]);
        string[] names = ["Bueu A", "O Grove C", "Caramiñal E", "Cambados A", "Cambados E", "Ferrol A"];
        var polygons = names.Select(n => new MusselRaftPolygonDto(n, 1, [])).ToList();

        var result = MusselRaftStatusService.Build(source, polygons);
        var byName = result.Polygons.ToDictionary(p => p.Polygon);

        Assert.Equal(HarvestStatus.PartiallyClosed, byName["Bueu A"].Status);
        Assert.Equal(HarvestStatus.Open, byName["O Grove C"].Status);
        Assert.Equal(2, byName["O Grove C"].Zones.Count);
        Assert.Equal(HarvestStatus.Closed, byName["Caramiñal E"].Status);
        Assert.Equal(HarvestStatus.Open, byName["Cambados A"].Status);
        Assert.Equal(HarvestStatus.Open, byName["Cambados E"].Status);
        Assert.Equal(HarvestStatus.Unknown, byName["Ferrol A"].Status);
        Assert.Empty(byName["Ferrol A"].Zones);
        Assert.Empty(result.UnmatchedZones);
    }

    [Fact]
    public async Task GetPolygonStatus_CombinesIntecmarWithPescaDeGaliciaPolygons()
    {
        var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            var pesca = new FakeUpstreamHandler(new Dictionary<string, string>
            {
                ["ubicacion-cuadriculas/visor"] = "pescadegalicia-visor.html",
                ["ubicacion-cuadriculas/cargar-mapa"] = "pescadegalicia-cuadriculas.json",
                ["ubicacion-cuadriculas/cargar-poligonos"] = "pescadegalicia-poligonos.json",
            });
            services.AddHttpClient<PescaDeGaliciaClient>().ConfigurePrimaryHttpMessageHandler(() => pesca);
            services.AddHttpClient<IntecmarClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new FakeUpstreamHandler("intecmar-bi-cv.json"));
        }));

        var services = new ServiceCollection();
        services.AddStuarApiClient(app.Server.BaseAddress).ConfigurePrimaryHttpMessageHandler(() => app.Server.CreateHandler());
        var result = await services.BuildServiceProvider().GetRequiredService<IStuarApiClient>().GetMusselRaftPolygonStatusesAsync();

        Assert.Equal(new DateTimeOffset(2026, 12, 24, 7, 49, 0, TimeSpan.Zero), result.UpdatedAt.ToUniversalTime());
        Assert.Equal(["Cambados B", "Cangas A", "Cangas B"], result.Polygons.Select(p => p.Polygon));
        Assert.Equal([HarvestStatus.Closed, HarvestStatus.Open, HarvestStatus.Unknown], result.Polygons.Select(p => p.Status));

        var cambados = result.Polygons[0].Zones.Single();
        Assert.Equal(["Lipofílicas", "PSP"], cambados.Toxins);
        Assert.Equal("C3", cambados.StatusCode);
        Assert.Equal(new DateOnly(2026, 10, 2), cambados.LastResolutionDate);
        Assert.Equal(HarvestStatus.Open, Assert.Single(cambados.Exceptions).Status);

        Assert.Equal("Zona Nova", Assert.Single(result.UnmatchedZones).Name);
    }

    [Fact]
    public async Task GetPolygonStatus_Returns502_WhenIntecmarFails()
    {
        var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddHttpClient<IntecmarClient>().ConfigurePrimaryHttpMessageHandler(() =>
                new FakeUpstreamHandler("intecmar-bi-cv.json", HttpStatusCode.ServiceUnavailable))));

        var response = await app.CreateClient().GetAsync(ApiRoutes.Observation.MusselRaftPolygonStatus);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    private static IcEstadoZona Zone(string code, string name, string status, params string[] toxins) =>
        new("BI_CV", code, name, status, [.. toxins], status == "Aberta" ? "B1" : "C3", new DateTime(2026, 12, 1), []);
}
