using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Stuar.IO.Api.Coast.Intecmar;
using Stuar.IO.Api.Coast.PescaDeGalicia;

namespace Stuar.IO.Api.Coast;

internal static class CoastServiceCollectionExtensions
{
    public static IServiceCollection AddCoast(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.TryAddSingleton(TimeProvider.System);

        services.AddOptions<PescaDeGaliciaOptions>()
            .BindConfiguration(PescaDeGaliciaOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<PescaDeGaliciaClient>((sp, http) =>
            {
                http.BaseAddress = sp.GetRequiredService<IOptions<PescaDeGaliciaOptions>>().Value.BaseUrl;
                http.Timeout = TimeSpan.FromSeconds(60);
            })
            // La cookie de sesión se reenvía a mano, solo dentro de cada descarga.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { UseCookies = false });

        services.AddScoped<IMusselRaftService, MusselRaftService>();
        services.AddSingleton<ProductionZones.IProductionZoneAreaService, ProductionZones.ProductionZoneAreaService>();

        services.AddOptions<IntecmarOptions>()
            .BindConfiguration(IntecmarOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<IntecmarClient>((sp, http) =>
        {
            http.BaseAddress = sp.GetRequiredService<IOptions<IntecmarOptions>>().Value.BaseUrl;
            http.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddScoped<IMusselRaftStatusService, MusselRaftStatusService>();
        return services;
    }
}
