using Stuar.IO.Contracts.Coast;
using Stuar.IO.Contracts.Forecast;
using Stuar.IO.Contracts.Observation;
using Stuar.IO.Contracts.Rias;

namespace Stuar.IO.Client;

public interface IStuarApiClient
{
    Task<IReadOnlyList<RiaDto>> GetRiasAsync(CancellationToken cancellationToken = default);

    Task<RiaDto?> GetRiaAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Últimas medidas de las plataformas del Observatorio Costeiro da Xunta de Galicia.</summary>
    Task<IReadOnlyList<PlatformDto>> GetPlatformsAsync(CancellationToken cancellationToken = default);

    /// <summary>Estaciones meteorológicas de MeteoGalicia situadas junto a las rías.</summary>
    Task<IReadOnlyList<WeatherStationDto>> GetCoastalStationsAsync(CancellationToken cancellationToken = default);

    /// <summary>Bateas de cultivo de mejillón y polígonos de bateas de Galicia.</summary>
    Task<MusselRaftsDto> GetMusselRaftsAsync(CancellationToken cancellationToken = default);

    /// <summary>Zonas de producción de moluscos con su delimitación (por ahora, GAL-09/06).</summary>
    Task<ProductionZoneAreasDto> GetProductionZoneAreasAsync(CancellationToken cancellationToken = default);

    /// <summary>Estado (abierto o cerrado por biotoxinas) de cada polígono de bateas, según el INTECMAR.</summary>
    Task<MusselRaftPolygonStatusesDto> GetMusselRaftPolygonStatusesAsync(CancellationToken cancellationToken = default);

    /// <summary>Predicción horaria de MeteoSIX (MeteoGalicia) para un punto de la costa.</summary>
    Task<PointForecastDto> GetPointForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}
