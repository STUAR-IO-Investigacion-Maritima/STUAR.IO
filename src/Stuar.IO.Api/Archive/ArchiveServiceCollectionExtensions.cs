using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Options;

namespace Stuar.IO.Api.Archive;

internal static class ArchiveServiceCollectionExtensions
{
    /// <summary>
    /// Registra el histórico de datos. El servicio en segundo plano solo se añade si <c>Archive:Enabled</c> es true:
    /// los tests y el desarrollo normal no escriben nada.
    /// </summary>
    public static IServiceCollection AddArchive(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ArchiveOptions>()
            .BindConfiguration(ArchiveOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IArchiveStore>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<ArchiveOptions>>().Value;
            if (options.BlobServiceUri is { } uri)
            {
                // Identidad administrada en Azure; en local, la sesión de az login o del IDE.
                var blobs = new BlobServiceClient(uri, new DefaultAzureCredential());
                return new BlobArchiveStore(blobs.GetBlobContainerClient(options.Container));
            }
            var root = Path.Combine(sp.GetRequiredService<IHostEnvironment>().ContentRootPath, options.LocalPath);
            return new FileSystemArchiveStore(root);
        });
        services.AddSingleton<ArchiveCollector>();

        if (configuration.GetValue<bool>($"{ArchiveOptions.SectionName}:{nameof(ArchiveOptions.Enabled)}"))
        {
            services.AddHostedService<ArchiveBackgroundService>();
        }
        return services;
    }
}
