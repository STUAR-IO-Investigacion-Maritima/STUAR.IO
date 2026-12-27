using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Stuar.IO.UI.Maps;

namespace Stuar.IO.UI;

/// <summary>
/// Lo que cambia entre la web y la app en la interfaz compartida. La web la registra con su modo interactivo y sus
/// direcciones <c>/mapa/*.json</c>; la app no tiene servidor, así que su mapa pide los datos directamente a .NET.
/// </summary>
public sealed class StuarUiHost
{
    /// <summary>
    /// Modo de renderizado de los componentes interactivos (el mapa). En la web, <c>InteractiveServer</c>; en la app,
    /// <c>null</c>, porque allí todo es interactivo de por sí.
    /// </summary>
    public IComponentRenderMode? InteractiveRenderMode { get; init; }

    /// <summary>
    /// Si es <c>true</c>, el mapa pide sus datos por HTTP a la propia web (<c>/mapa/*.json</c>), con caché del navegador.
    /// Si es <c>false</c>, los pide a .NET a través de la interoperabilidad con JavaScript.
    /// </summary>
    public bool MapDataOverHttp { get; init; }

    /// <summary>Muestra avisos para el desarrollador, como el de los datos legales sin completar.</summary>
    public bool IsDevelopment { get; init; }
}

public static class StuarUiServiceCollectionExtensions
{
    /// <summary>Registra lo que necesitan los componentes compartidos. Requiere el cliente de la API de Stuar.io.</summary>
    public static IServiceCollection AddStuarUi(this IServiceCollection services, StuarUiHost host)
    {
        services.AddSingleton(host);
        services.AddScoped<CoastMapDataSource>();
        return services;
    }
}
