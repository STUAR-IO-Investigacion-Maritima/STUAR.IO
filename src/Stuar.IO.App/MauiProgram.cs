using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stuar.IO.Client;
using Stuar.IO.UI;
using Stuar.IO.UI.Legal;
using Stuar.IO.UI.Maps;

namespace Stuar.IO.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        // La app no tiene servidor propio: lee su configuración de los archivos empaquetados y llama a la API pública.
        AddPackagedJson(builder.Configuration, "appsettings.json", optional: false);
        AddPackagedJson(builder.Configuration, "appsettings.local.json", optional: true);

        var apiBaseUrl = builder.Configuration["StuarApi:BaseUrl"]
            ?? throw new InvalidOperationException("Falta la configuración 'StuarApi:BaseUrl'.");

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddStuarApiClient(new Uri(apiBaseUrl));
        builder.Services.AddStuarUi(new StuarUiHost
        {
            // En la app todo es interactivo y el mapa pide los datos a .NET, sin HTTP a una web.
            InteractiveRenderMode = null,
            MapDataOverHttp = false,
#if DEBUG
            IsDevelopment = true,
#endif
        });
        builder.Services.AddOptions<GoogleMapsOptions>()
            .Bind(builder.Configuration.GetSection(GoogleMapsOptions.SectionName));
        builder.Services.AddOptions<LegalOptions>()
            .Bind(builder.Configuration.GetSection(LegalOptions.SectionName));

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static void AddPackagedJson(IConfigurationBuilder configuration, string name, bool optional)
    {
        if (optional && !FileSystem.AppPackageFileExistsAsync(name).GetAwaiter().GetResult())
        {
            return;
        }

        var stream = FileSystem.OpenAppPackageFileAsync(name).GetAwaiter().GetResult();

        // AddJsonStream lee el contenido al construir la configuración: se copia para poder cerrar el archivo ya.
        var copy = new MemoryStream();
        using (stream)
        {
            stream.CopyTo(copy);
        }
        copy.Position = 0;
        configuration.AddJsonStream(copy);
    }
}
