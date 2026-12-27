using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Stuar.IO.Api.Coast.PescaDeGalicia;
using Stuar.IO.Contracts.Coast;

namespace Stuar.IO.Api.Coast;

internal interface IMusselRaftService
{
    /// <summary>Bateas de cultivo de mejillón y polígonos de bateas de Galicia.</summary>
    Task<MusselRaftsDto> GetMusselRaftsAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Descarga las bateas del visor de Pesca de Galicia y las guarda en memoria. Si la fuente falla y ya hay datos,
/// se siguen sirviendo los anteriores y no se reintenta hasta pasado <see cref="RetryDelay"/>.
/// </summary>
internal sealed class MusselRaftService(
    PescaDeGaliciaClient client,
    IMemoryCache cache,
    IOptions<PescaDeGaliciaOptions> options,
    TimeProvider time,
    ILogger<MusselRaftService> logger) : IMusselRaftService
{
    private const string CacheKey = "pescadegalicia:bateas";
    private const string RetryKey = "pescadegalicia:bateas:reintento";
    internal static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(5);

    private static readonly SemaphoreSlim RefreshLock = new(1, 1);

    public async Task<MusselRaftsDto> GetMusselRaftsAsync(CancellationToken cancellationToken)
    {
        if (TryGetUsable(out var cached))
        {
            return cached;
        }

        await RefreshLock.WaitAsync(cancellationToken);
        try
        {
            if (TryGetUsable(out cached))
            {
                return cached;
            }

            try
            {
                var (grids, polygons) = await client.GetAllAsync(cancellationToken);
                var result = MusselRaftMapper.Map(grids, polygons, time.GetUtcNow());
                cache.Set(CacheKey, result);
                cache.Remove(RetryKey);
                return result;
            }
            catch (Exception ex) when (cached is not null && IsSourceFailure(ex, cancellationToken))
            {
                logger.LogWarning(ex, "Pesca de Galicia no responde; se sirven las bateas obtenidas el {RetrievedUtc:u}.",
                    cached.RetrievedUtc);
                cache.Set(RetryKey, true, RetryDelay);
                return cached;
            }
        }
        finally
        {
            RefreshLock.Release();
        }
    }

    /// <summary>Hay datos y están al día, o la fuente falló hace poco y todavía no toca reintentar.</summary>
    private bool TryGetUsable([NotNullWhen(true)] out MusselRaftsDto? cached)
    {
        if (!cache.TryGetValue(CacheKey, out cached) || cached is null)
        {
            return false;
        }

        var fresh = time.GetUtcNow() - cached.RetrievedUtc < options.Value.CacheDuration;
        return fresh || cache.TryGetValue(RetryKey, out _);
    }

    private static bool IsSourceFailure(Exception ex, CancellationToken cancellationToken) =>
        ex is HttpRequestException or JsonException
        || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested);
}
