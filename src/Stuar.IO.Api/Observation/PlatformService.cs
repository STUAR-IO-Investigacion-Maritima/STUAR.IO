using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Stuar.IO.Api.Observation.ObservatorioCosteiro;
using Stuar.IO.Contracts.Observation;

namespace Stuar.IO.Api.Observation;

/// <summary>Falta la clave de acceso a la API del Observatorio Costeiro.</summary>
public sealed class DataSourceNotConfiguredException(string message) : InvalidOperationException(message);

public interface IPlatformService
{
    Task<IReadOnlyList<PlatformDto>> GetPlatformsAsync(CancellationToken cancellationToken);
}

/// <summary>Últimas medidas de las plataformas del Observatorio Costeiro, con caché para no saturar la fuente.</summary>
internal sealed class PlatformService(
    ObservatorioCosteiroClient client,
    IMemoryCache cache,
    IOptions<ObservatorioCosteiroOptions> options) : IPlatformService
{
    private const string CacheKey = "observatoriocosteiro:plataformas";

    public async Task<IReadOnlyList<PlatformDto>> GetPlatformsAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.IsConfigured)
        {
            throw new DataSourceNotConfiguredException(
                $"Falta '{ObservatorioCosteiroOptions.SectionName}:ApiKey'. Solicita una clave a la Xunta de Galicia y configúrala con user-secrets.");
        }

        return await cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = options.Value.CacheDuration;
            var boias = await client.GetActivePlatformsAsync(cancellationToken);
            return (IReadOnlyList<PlatformDto>)boias.Select(ObservatorioCosteiroMapper.ToPlatform).ToList();
        }) ?? [];
    }
}
