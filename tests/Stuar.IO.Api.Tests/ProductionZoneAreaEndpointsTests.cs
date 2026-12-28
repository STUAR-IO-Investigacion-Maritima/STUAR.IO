using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Stuar.IO.Api.Geo;
using Stuar.IO.Client;
using Stuar.IO.Contracts.Coast;

namespace Stuar.IO.Api.Tests;

public sealed class ProductionZoneAreaEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private IStuarApiClient CreateClient()
    {
        var http = factory.CreateClient();
        var services = new ServiceCollection();
        services.AddStuarApiClient(http.BaseAddress!)
            .ConfigurePrimaryHttpMessageHandler(() => factory.Server.CreateHandler());
        return services.BuildServiceProvider().GetRequiredService<IStuarApiClient>();
    }

    private async Task<ProductionZoneAreaDto> GetCarrilZoneAsync() =>
        Assert.Single((await CreateClient().GetProductionZoneAreasAsync()).Zones, z => z.Code == "GAL-09/06");

    [Fact]
    public async Task GetProductionZoneAreas_StartsAtPuntaChazoFromTheOrder()
    {
        var zone = await GetCarrilZoneAsync();

        // Primer vértice de la Orden APA/827/2025 (ETRS89 / UTM 29N), convertido como el resto de la API.
        var (lat, lon) = UtmConverter.ToLatLon(511684.37, 4717105.39, zone: 29);
        var outer = zone.Rings[0];
        Assert.Equal(lat, outer[0].Latitude, 5);
        Assert.Equal(lon, outer[0].Longitude, 5);
        Assert.Equal(outer[0], outer[^1]); // anillo cerrado
        Assert.True(outer.Count > 100, "El contorno debe seguir la costa, no ser solo la línea de cierre.");
    }

    [Theory]
    [InlineData(42.6122, -8.7860, true)]   // Arenal frente a Carril
    [InlineData(42.6000, -8.7900, true)]   // Ensenada de Vilagarcía
    [InlineData(42.6187, -8.7841, false)]  // Illa de Cortegada (hueco)
    [InlineData(42.5550, -8.9900, false)]  // Ribeira, fuera de la zona
    public async Task GetProductionZoneAreas_CoversTheInnerRia(double latitude, double longitude, bool expected)
    {
        var zone = await GetCarrilZoneAsync();

        var inside = Contains(zone.Rings[0], latitude, longitude) && !zone.Rings.Skip(1).Any(h => Contains(h, latitude, longitude));
        Assert.Equal(expected, inside);
    }

    private static bool Contains(IReadOnlyList<GeoPointDto> ring, double latitude, double longitude)
    {
        var inside = false;
        for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
        {
            var (a, b) = (ring[i], ring[j]);
            if ((a.Latitude > latitude) != (b.Latitude > latitude)
                && longitude < (b.Longitude - a.Longitude) * (latitude - a.Latitude) / (b.Latitude - a.Latitude) + a.Longitude)
            {
                inside = !inside;
            }
        }
        return inside;
    }
}
