using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stuar.IO.Api.Forecast.MeteoSix;
using Stuar.IO.Client;
using Stuar.IO.Contracts;
using Stuar.IO.Contracts.Forecast;

namespace Stuar.IO.Api.Tests;

public sealed class PointForecastEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    // 11:30 UTC: la hora de las 11:00+01 (10:00 UTC) ya ha pasado y no debe aparecer.
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 11, 30, 0, TimeSpan.Zero);

    private static readonly Dictionary<string, string> Normal = new()
    {
        ["sky_state"] = "meteosix-atmosfera.json",
        ["significative_wave_height"] = "meteosix-fuera-de-malla.json",
        ["sea_water_temperature"] = "meteosix-agua.json",
    };

    /// <summary>Simula MeteoSIX: elige el fichero según la primera variable pedida.</summary>
    private sealed class FakeMeteoSix(IReadOnlyDictionary<string, string> fixturesByFirstVariable) : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            lock (Requests)
            {
                Requests.Add(request.RequestUri!);
            }
            var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query);
            var first = query["variables"]!.Split(',')[0];
            var body = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixturesByFirstVariable[first]));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private (WebApplicationFactory<Program> App, FakeMeteoSix Upstream) CreateApp(
        string? apiKey = "clave-de-prueba", Dictionary<string, string>? fixtures = null)
    {
        var upstream = new FakeMeteoSix(fixtures ?? Normal);
        var app = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["MeteoSix:ApiKey"] = apiKey }));
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(new FixedTime(Now));
                services.AddHttpClient<MeteoSixClient>().ConfigurePrimaryHttpMessageHandler(() => upstream);
            });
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
    public async Task GetPointForecast_DropsWaveDirectionsOutsideDegreeRange()
    {
        // MeteoSIX (WW3) devuelve a veces direcciones como -0.51 aunque declara grados: no se muestran.
        var (app, _) = CreateApp(fixtures: new(Normal) { ["significative_wave_height"] = "meteosix-oleaje.json" });

        var forecast = await CreateClient(app).GetPointForecastAsync(42.2913, -8.8318);

        Assert.Equal(0.95, forecast.Hours[0].WaveHeight);
        Assert.Null(forecast.Hours[0].WaveDirection);
        Assert.Equal(301.5, forecast.Hours[1].WaveDirection);
    }

    [Fact]
    public async Task GetPointForecast_MergesGroupsIntoUpcomingHours()
    {
        var (app, _) = CreateApp();

        var forecast = await CreateClient(app).GetPointForecastAsync(42.2913, -8.8318);

        // Sin la hora ya pasada; el último día sin variables no añade horas.
        Assert.Equal(
            [Now.AddMinutes(-30), Now.AddMinutes(30), new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero)],
            forecast.Hours.Select(h => h.TimeUtc));

        var first = forecast.Hours[0];
        Assert.Equal("PARTLY_CLOUDY", first.SkyState);
        Assert.Equal(12, first.Temperature);
        Assert.Equal(18.4, first.WindSpeed);
        Assert.Equal(315.2, first.WindDirection);
        Assert.Null(first.Precipitation); // -9999: sin dato
        Assert.Null(first.RelativeHumidity); // «values»: null
        Assert.Equal(13.6, first.SeaTemperature);
        Assert.Equal(35.21, first.Salinity); // llega como texto

        var second = forecast.Hours[1];
        Assert.Equal(0.4, second.Precipitation);
        Assert.Null(second.Salinity);
        Assert.Equal(9, forecast.Hours[2].Temperature);
        Assert.Null(forecast.Hours[2].SeaTemperature);
    }

    [Fact]
    public async Task GetPointForecast_ReportsGroupsOutsideTheModelGrid()
    {
        var (app, _) = CreateApp();

        var forecast = await CreateClient(app).GetPointForecastAsync(42.2913, -8.8318);

        Assert.Equal([ForecastGroup.Waves], forecast.UnavailableGroups);
        Assert.All(forecast.Hours, h => Assert.Null(h.WaveHeight));
        Assert.Equal(
            ["sky_state:WRF", "temperature:WRF", "wind:WRF", "precipitation_amount:WRF", "sea_water_temperature:MOHID", "sea_water_salinity:MOHID"],
            forecast.Sources.Select(s => $"{s.Variable}:{s.Model}"));
        Assert.Equal("Vigo", forecast.Sources.Last().Grid);
    }

    [Fact]
    public async Task GetPointForecast_SendsKeyAndLongitudeFirst_AndSharesCacheBetweenNearbyPoints()
    {
        var (app, upstream) = CreateApp();
        var client = CreateClient(app);

        var forecast = await client.GetPointForecastAsync(42.2913, -8.8318);
        await client.GetPointForecastAsync(42.2921, -8.8309); // a unos 100 m: misma celda de 0,005°

        Assert.Equal(42.29, forecast.Latitude);
        Assert.Equal(-8.83, forecast.Longitude);
        Assert.Equal(3, upstream.Requests.Count); // una por grupo, solo la primera vez
        Assert.All(upstream.Requests, uri =>
        {
            var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
            Assert.EndsWith("/apiv5/getNumericForecastInfo", uri.AbsolutePath);
            Assert.Equal("-8.83,42.29", query["coords"]);
            Assert.Equal("clave-de-prueba", query["API_KEY"]);
            Assert.Equal("es", query["lang"]);
        });
    }

    [Fact]
    public async Task GetPointForecast_WithoutKey_Returns503()
    {
        var (app, upstream) = CreateApp(apiKey: null);

        var response = await app.CreateClient().GetAsync(ApiRoutes.Forecast.PointAt(42.29, -8.83));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Empty(upstream.Requests);
    }

    [Fact]
    public async Task GetPointForecast_RejectedKey_Returns502()
    {
        var everything = Normal.ToDictionary(f => f.Key, _ => "meteosix-clave-no-valida.json");
        var (app, _) = CreateApp(fixtures: everything);

        var response = await app.CreateClient().GetAsync(ApiRoutes.Forecast.PointAt(42.29, -8.83));

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task GetPointForecast_NoGroupAvailable_Returns404()
    {
        var everything = Normal.ToDictionary(f => f.Key, _ => "meteosix-fuera-de-malla.json");
        var (app, _) = CreateApp(fixtures: everything);

        var response = await app.CreateClient().GetAsync(ApiRoutes.Forecast.PointAt(42.29, -8.83));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(40.4, -3.7)] // Madrid
    [InlineData(42.29, -12)] // mar abierto, fuera de los modelos de las rías
    public async Task GetPointForecast_OutsideGalicia_Returns400(double lat, double lon)
    {
        var (app, upstream) = CreateApp();

        var response = await app.CreateClient().GetAsync(ApiRoutes.Forecast.PointAt(lat, lon));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(upstream.Requests);
    }

    [Theory]
    [InlineData("2026-12-27T13:00:00+01", "2026-12-27T12:00:00Z")]
    [InlineData("2026-07-01T13:00:00+02", "2026-07-01T11:00:00Z")]
    [InlineData("2026-12-27T13:00:00+01:00", "2026-12-27T12:00:00Z")]
    [InlineData("2026-12-27T13:00:00Z", "2026-12-27T13:00:00Z")]
    public void TryParseTime_AcceptsMeteoSixOffsets(string text, string expectedUtc)
    {
        Assert.True(MeteoSixMapper.TryParseTime(text, out var utc));
        Assert.Equal(DateTimeOffset.Parse(expectedUtc, System.Globalization.CultureInfo.InvariantCulture), utc);
        Assert.Equal(TimeSpan.Zero, utc.Offset);
    }
}
