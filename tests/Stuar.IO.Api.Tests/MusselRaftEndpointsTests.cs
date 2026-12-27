using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Stuar.IO.Api.Coast.PescaDeGalicia;
using Stuar.IO.Client;
using Stuar.IO.Contracts;

namespace Stuar.IO.Api.Tests;

public sealed class MusselRaftEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Dictionary<string, string> Fixtures = new()
    {
        ["ubicacion-cuadriculas/visor"] = "pescadegalicia-visor.html",
        ["ubicacion-cuadriculas/cargar-mapa"] = "pescadegalicia-cuadriculas.json",
        ["ubicacion-cuadriculas/cargar-poligonos"] = "pescadegalicia-poligonos.json",
    };

    private (WebApplicationFactory<Program> App, FakeUpstreamHandler Upstream) CreateApp(
        HttpStatusCode status = HttpStatusCode.OK, TimeSpan? cacheDuration = null)
    {
        var upstream = new FakeUpstreamHandler(Fixtures, status);
        upstream.ResponseHeaders["Set-Cookie"] = "SESSION=abc123; Path=/; HttpOnly";

        var app = factory.WithWebHostBuilder(builder =>
        {
            if (cacheDuration is { } duration)
            {
                builder.UseSetting("PescaDeGalicia:CacheDuration", duration.ToString());
            }
            builder.ConfigureTestServices(services =>
                services.AddHttpClient<PescaDeGaliciaClient>().ConfigurePrimaryHttpMessageHandler(() => upstream));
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
    public async Task GetMusselRafts_KeepsOnlyOccupiedRafts_SortedByPolygonAndGrid()
    {
        var (app, _) = CreateApp();

        var data = await CreateClient(app).GetMusselRaftsAsync();

        // Fuera: la cuadrícula libre, la que está en trámite y la línea de cultivo. La cuadrícula 2 va antes que la 15.
        Assert.Equal(["RA02224", "RA00002", "RA00015"], data.Rafts.Select(r => r.RegistryNumber));
        Assert.Equal(["Cambados B", "Cangas A", "Cangas A"], data.Rafts.Select(r => r.Polygon));
        Assert.Equal("DORINDA III", data.Rafts[1].Name);
    }

    [Fact]
    public async Task GetMusselRafts_ConvertsUtm29ToWgs84()
    {
        var (app, _) = CreateApp();

        var nauta = (await CreateClient(app).GetMusselRaftsAsync()).Rafts.Single(r => r.RegistryNumber == "RA00015");

        // 513983.40 E, 4682241.16 N (ETRS89 / UTM 29N): Ría de Vigo, frente a Cangas.
        Assert.Equal(42.292268, nauta.Latitude, 5);
        Assert.Equal(-8.830376, nauta.Longitude, 5);
        Assert.Equal("15", nauta.Grid);
        Assert.Equal("Concesión (10 anos)", nauta.PermitType);
    }

    [Fact]
    public async Task GetMusselRafts_ReportsRegisteredLocationOnlyWhenItDiffers()
    {
        var (app, _) = CreateApp();

        var rafts = (await CreateClient(app).GetMusselRaftsAsync()).Rafts;

        var moved = rafts.Single(r => r.RegistryNumber == "RA02224");
        Assert.Equal("O Grove A", moved.RegisteredPolygon);
        Assert.Equal("99", moved.RegisteredGrid);

        // " 15" en el registro equivale a la cuadrícula 15: no se informa.
        var same = rafts.Single(r => r.RegistryNumber == "RA00015");
        Assert.Null(same.RegisteredPolygon);
        Assert.Null(same.RegisteredGrid);
    }

    [Fact]
    public async Task GetMusselRafts_GroupsPolygonPartsAndCountsRafts()
    {
        var (app, _) = CreateApp();

        var polygons = (await CreateClient(app).GetMusselRaftsAsync()).Polygons;

        Assert.Equal(["Cambados B", "Cangas A", "Cangas B"], polygons.Select(p => p.Name));
        Assert.Equal([1, 2, 0], polygons.Select(p => p.RaftCount));
        Assert.Equal(2, polygons[0].Areas.Count);
        Assert.Equal(6, polygons[1].Areas[0].Count);
        Assert.InRange(polygons[1].Areas[0][0].Latitude, 42.29, 42.30);
    }

    [Fact]
    public async Task GetMusselRafts_SendsSessionCookieAndCsrfTokenFromViewer()
    {
        var (app, upstream) = CreateApp();

        await CreateClient(app).GetMusselRaftsAsync();

        Assert.Equal(HttpMethod.Get, upstream.Requests[0].Method);
        var posts = upstream.Requests.Where(r => r.Method == HttpMethod.Post).ToList();
        Assert.Equal(
            ["/ubicacion-cuadriculas/cargar-mapa", "/ubicacion-cuadriculas/cargar-poligonos"],
            posts.Select(r => r.RequestUri!.AbsolutePath));
        Assert.All(posts, r =>
        {
            Assert.Equal("token-de-proba", r.Headers.GetValues("X-CSRF-TOKEN").Single());
            Assert.Equal("SESSION=abc123", r.Headers.GetValues("Cookie").Single());
        });
    }

    [Fact]
    public async Task GetMusselRafts_Returns502_WhenSourceFailsWithoutPreviousData()
    {
        var (app, _) = CreateApp(HttpStatusCode.InternalServerError);

        var response = await app.CreateClient().GetAsync(ApiRoutes.Coast.MusselRafts);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task GetMusselRafts_ServesPreviousData_WhenSourceFails_AndWaitsBeforeRetrying()
    {
        // Caducidad cero: cada petición intentaría descargar de nuevo.
        var (app, upstream) = CreateApp(cacheDuration: TimeSpan.Zero);
        var client = CreateClient(app);
        var first = await client.GetMusselRaftsAsync();

        upstream.Status = HttpStatusCode.ServiceUnavailable;
        var second = await client.GetMusselRaftsAsync();
        var requestsAfterFailure = upstream.Requests.Count;
        var third = await client.GetMusselRaftsAsync();

        Assert.Equal(first.RetrievedUtc, second.RetrievedUtc);
        Assert.Equal(first.Rafts.Count, second.Rafts.Count);
        Assert.Equal(first.RetrievedUtc, third.RetrievedUtc);
        Assert.Equal(requestsAfterFailure, upstream.Requests.Count);
    }
}
