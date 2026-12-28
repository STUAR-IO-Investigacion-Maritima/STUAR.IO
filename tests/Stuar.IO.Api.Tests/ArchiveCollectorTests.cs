using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Stuar.IO.Api.Archive;
using Stuar.IO.Api.Coast.Intecmar;
using Stuar.IO.Api.Observation.MeteoGalicia;

namespace Stuar.IO.Api.Tests;

public sealed class ArchiveCollectorTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private static readonly Dictionary<string, string> Fixtures = new()
    {
        ["EstadoZonasBiotoxinas"] = "intecmar-bi-cv.json",
        ["listaEstacionsMeteo.action"] = "meteogalicia-lista.json",
        ["ultimos10minEstacionsMeteo.action"] = "meteogalicia-ultimos10min.json",
        ["ultimosHorariosEstacions.action"] = "meteogalicia-horarios.json",
    };

    private readonly string root = Path.Combine(Path.GetTempPath(), "stuario-historico-" + Guid.NewGuid().ToString("N"));
    private readonly ManualTimeProvider clock = new(new DateTimeOffset(2026, 12, 28, 9, 30, 0, TimeSpan.Zero));

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Aplicación con las fuentes simuladas y el histórico en una carpeta temporal.</summary>
    private (WebApplicationFactory<Program> App, FakeUpstreamHandler Upstream) CreateApp()
    {
        var upstream = new FakeUpstreamHandler(Fixtures);
        var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<IntecmarClient>().ConfigurePrimaryHttpMessageHandler(() => upstream);
            services.AddHttpClient<MeteoGaliciaClient>().ConfigurePrimaryHttpMessageHandler(() => upstream);
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
            services.Replace(ServiceDescriptor.Singleton<IArchiveStore>(new FileSystemArchiveStore(root)));
        }));
        return (app, upstream);
    }

    private static ArchiveCollector Collector(WebApplicationFactory<Program> app) => app.Services.GetRequiredService<ArchiveCollector>();

    private string[] Lines(string path) => File.ReadAllLines(Path.Combine(root, path));

    [Fact]
    public void Archive_IsDisabledByDefault()
    {
        var (app, _) = CreateApp();

        Assert.DoesNotContain(app.Services.GetServices<IHostedService>(), s => s is ArchiveBackgroundService);
    }

    [Fact]
    public async Task CaptureIntecmar_StoresOriginalResponseOnce_AndAgainOnTheNextDay()
    {
        var (app, upstream) = CreateApp();

        Assert.True(await Collector(app).CaptureIntecmarAsync(CancellationToken.None));
        Assert.False(await Collector(app).CaptureIntecmarAsync(CancellationToken.None));

        // Se piden todas las zonas (sin filtrar por grupo de especies).
        Assert.All(upstream.Requests, r => Assert.Equal("", r.RequestUri!.Query));

        // Sin BOM: el fichero empieza directamente por el JSON.
        Assert.Equal((byte)'{', File.ReadAllBytes(Path.Combine(root, "intecmar/estado-zonas/2026/12/2026-12-28.jsonl"))[0]);
        var lines = Lines("intecmar/estado-zonas/2026/12/2026-12-28.jsonl");
        var record = JsonNode.Parse(Assert.Single(lines))!;
        Assert.Equal("2026-12-28T09:30:00Z", record["capturedUtc"]!.GetValue<string>());
        Assert.Equal("https://www.intecmar.gal/Api/EstadoZonasProducion/EstadoZonasBiotoxinas", record["source"]!.GetValue<string>());
        Assert.Equal(64, record["sha256"]!.GetValue<string>().Length);
        Assert.NotEmpty(record["data"]!["estadoZonas"]!.AsArray());

        // Al día siguiente se empieza un fichero nuevo, aunque el estado no haya cambiado.
        clock.Advance(TimeSpan.FromDays(1));
        Assert.True(await Collector(app).CaptureIntecmarAsync(CancellationToken.None));
        Assert.Single(Lines("intecmar/estado-zonas/2026/12/2026-12-29.jsonl"));
    }

    [Fact]
    public async Task CaptureIntecmar_AfterRestart_DoesNotRepeatUnchangedState()
    {
        var (first, _) = CreateApp();
        Assert.True(await Collector(first).CaptureIntecmarAsync(CancellationToken.None));

        // Otra instancia de la aplicación (p. ej. tras un despliegue) con el mismo almacén.
        var (second, _) = CreateApp();
        Assert.False(await Collector(second).CaptureIntecmarAsync(CancellationToken.None));

        Assert.Single(Lines("intecmar/estado-zonas/2026/12/2026-12-28.jsonl"));
    }

    [Fact]
    public async Task CaptureLatestMeasurements_AsksOnlyForCoastalStations()
    {
        var (app, upstream) = CreateApp();

        Assert.True(await Collector(app).CaptureLatestMeasurementsAsync(CancellationToken.None));
        Assert.False(await Collector(app).CaptureLatestMeasurementsAsync(CancellationToken.None));

        var request = upstream.Requests.Last(r => r.RequestUri!.AbsolutePath.EndsWith("ultimos10minEstacionsMeteo.action"));
        Assert.Equal("?idEst=10800,10906", request.RequestUri!.Query);

        var record = JsonNode.Parse(Assert.Single(Lines("meteogalicia/10min/2026/12/2026-12-28.jsonl")))!;
        Assert.Equal(10800, record["data"]!["listUltimos10min"]![0]!["idEstacion"]!.GetValue<int>());
    }

    [Fact]
    public async Task CaptureHourly_RunsOncePerDay_AfterTheConfiguredHour()
    {
        var (app, upstream) = CreateApp();
        clock.SetUtcNow(new DateTimeOffset(2026, 12, 28, 1, 59, 0, TimeSpan.Zero));

        Assert.False(await Collector(app).CaptureHourlyIfDueAsync(CancellationToken.None));
        Assert.DoesNotContain(upstream.Requests, r => r.RequestUri!.AbsolutePath.EndsWith("ultimosHorariosEstacions.action"));

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.True(await Collector(app).CaptureHourlyIfDueAsync(CancellationToken.None));
        Assert.False(await Collector(app).CaptureHourlyIfDueAsync(CancellationToken.None));

        var request = Assert.Single(upstream.Requests, r => r.RequestUri!.AbsolutePath.EndsWith("ultimosHorariosEstacions.action"));
        Assert.Equal("?idEst=10800,10906&numHoras=48", request.RequestUri!.Query);
        Assert.Single(Lines("meteogalicia/horarios/2026/12/2026-12-28.jsonl"));
    }

    /// <summary>Reloj manual para los tests.</summary>
    private sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset now = start;

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan delta) => now += delta;

        public void SetUtcNow(DateTimeOffset value) => now = value;
    }
}
