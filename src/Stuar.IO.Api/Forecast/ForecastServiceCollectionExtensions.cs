using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Stuar.IO.Api.Forecast.MeteoSix;

namespace Stuar.IO.Api.Forecast;

internal static class ForecastServiceCollectionExtensions
{
    public static IServiceCollection AddForecast(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.TryAddSingleton(TimeProvider.System);

        services.AddOptions<MeteoSixOptions>()
            .BindConfiguration(MeteoSixOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<MeteoSixClient>((sp, http) =>
        {
            http.BaseAddress = sp.GetRequiredService<IOptions<MeteoSixOptions>>().Value.BaseUrl;
            http.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddScoped<IPointForecastService, PointForecastService>();
        return services;
    }
}
