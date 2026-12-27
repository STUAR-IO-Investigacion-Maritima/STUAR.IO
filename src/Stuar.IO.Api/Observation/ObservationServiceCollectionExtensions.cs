using Microsoft.Extensions.Options;
using Stuar.IO.Api.Observation.MeteoGalicia;
using Stuar.IO.Api.Observation.ObservatorioCosteiro;

namespace Stuar.IO.Api.Observation;

internal static class ObservationServiceCollectionExtensions
{
    public static IServiceCollection AddObservation(this IServiceCollection services)
    {
        services.AddMemoryCache();

        services.AddOptions<ObservatorioCosteiroOptions>()
            .BindConfiguration(ObservatorioCosteiroOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<ObservatorioCosteiroClient>((sp, http) =>
        {
            var options = sp.GetRequiredService<IOptions<ObservatorioCosteiroOptions>>().Value;
            http.BaseAddress = options.BaseUrl;
            http.Timeout = TimeSpan.FromSeconds(20);
            if (options.IsConfigured)
            {
                http.DefaultRequestHeaders.Add("apikey", options.ApiKey);
            }
        });

        services.AddScoped<IPlatformService, PlatformService>();

        services.AddOptions<MeteoGaliciaOptions>()
            .BindConfiguration(MeteoGaliciaOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<MeteoGaliciaClient>((sp, http) =>
        {
            http.BaseAddress = sp.GetRequiredService<IOptions<MeteoGaliciaOptions>>().Value.BaseUrl;
            http.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddScoped<ICoastalStationService, CoastalStationService>();
        return services;
    }
}
