using Microsoft.Extensions.DependencyInjection;

namespace Stuar.IO.Client;

public static class ServiceCollectionExtensions
{
    /// <summary>Registra <see cref="IStuarApiClient"/> apuntando a la URL base de la API.</summary>
    public static IHttpClientBuilder AddStuarApiClient(this IServiceCollection services, Uri baseAddress) =>
        services.AddHttpClient<IStuarApiClient, StuarApiClient>(client => client.BaseAddress = baseAddress);
}
