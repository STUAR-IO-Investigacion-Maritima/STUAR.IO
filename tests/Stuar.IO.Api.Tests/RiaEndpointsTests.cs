using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Stuar.IO.Client;
using Stuar.IO.Contracts.Rias;

namespace Stuar.IO.Api.Tests;

public sealed class RiaEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private IStuarApiClient CreateClient()
    {
        var http = factory.CreateClient();
        var services = new ServiceCollection();
        services.AddStuarApiClient(http.BaseAddress!)
            .ConfigurePrimaryHttpMessageHandler(() => factory.Server.CreateHandler());
        return services.BuildServiceProvider().GetRequiredService<IStuarApiClient>();
    }

    [Fact]
    public async Task GetRias_ReturnsCatalogue()
    {
        var rias = await CreateClient().GetRiasAsync();

        Assert.NotEmpty(rias);
        Assert.Contains(rias, r => r.Id == "arousa" && r.Zone == RiaZone.RiasBaixas);
    }

    [Fact]
    public async Task GetRia_UnknownId_ReturnsNull()
    {
        var ria = await CreateClient().GetRiaAsync("no-existe");

        Assert.Null(ria);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
