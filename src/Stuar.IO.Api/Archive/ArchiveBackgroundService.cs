using Microsoft.Extensions.Options;

namespace Stuar.IO.Api.Archive;

/// <summary>
/// Lanza periódicamente las capturas del histórico. Cada fuente tiene su propio ciclo: un fallo de una (caída del
/// servicio, respuesta no válida) se registra en el log y se reintenta en la siguiente vuelta, sin afectar a las demás.
/// </summary>
internal sealed class ArchiveBackgroundService(
    ArchiveCollector collector,
    IOptions<ArchiveOptions> options,
    TimeProvider time,
    ILogger<ArchiveBackgroundService> logger) : BackgroundService
{
    /// <summary>Cada cuánto se comprueba si toca guardar el resumen horario del día.</summary>
    private static readonly TimeSpan HourlyCheckInterval = TimeSpan.FromMinutes(15);

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        logger.LogInformation("Histórico activado: INTECMAR cada {Intecmar}, estaciones cada {Latest}.",
            settings.IntecmarInterval, settings.LatestInterval);

        return Task.WhenAll(
            RunEveryAsync("estado de las zonas del INTECMAR", settings.IntecmarInterval, collector.CaptureIntecmarAsync, stoppingToken),
            RunEveryAsync("medidas 10-minutales de las estaciones", settings.LatestInterval, collector.CaptureLatestMeasurementsAsync, stoppingToken),
            RunEveryAsync("datos horarios de las estaciones", HourlyCheckInterval, collector.CaptureHourlyIfDueAsync, stoppingToken));
    }

    private async Task RunEveryAsync(
        string name, TimeSpan interval, Func<CancellationToken, Task<bool>> capture, CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(interval, time);
        do
        {
            try
            {
                if (await capture(stoppingToken))
                {
                    logger.LogDebug("Histórico: {Name} guardado.", name);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Histórico: no se ha podido guardar {Name}; se reintentará.", name);
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
