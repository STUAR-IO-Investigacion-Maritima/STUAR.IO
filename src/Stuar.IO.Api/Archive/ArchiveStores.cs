using System.Text;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Specialized;

namespace Stuar.IO.Api.Archive;

/// <summary>Almacén del histórico: ficheros de texto (JSON por líneas) identificados por una ruta relativa.</summary>
public interface IArchiveStore
{
    /// <summary>Añade una línea al final del fichero, creándolo si no existe.</summary>
    Task AppendLineAsync(string path, string line, CancellationToken cancellationToken);

    /// <summary>Indica si el fichero existe.</summary>
    Task<bool> ExistsAsync(string path, CancellationToken cancellationToken);

    /// <summary>Última línea del fichero, o null si no existe o está vacío.</summary>
    Task<string?> ReadLastLineAsync(string path, CancellationToken cancellationToken);
}

/// <summary>Histórico en una carpeta local (desarrollo).</summary>
internal sealed class FileSystemArchiveStore(string root) : IArchiveStore
{
    /// <summary>UTF-8 sin BOM: cada línea debe poder leerse como JSON tal cual.</summary>
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task AppendLineAsync(string path, string line, CancellationToken cancellationToken)
    {
        var file = Resolve(path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await gate.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(file, line + "\n", Utf8, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken) => Task.FromResult(File.Exists(Resolve(path)));

    public async Task<string?> ReadLastLineAsync(string path, CancellationToken cancellationToken)
    {
        var file = Resolve(path);
        if (!File.Exists(file))
        {
            return null;
        }
        var lines = await File.ReadAllLinesAsync(file, Utf8, cancellationToken);
        return lines.LastOrDefault(l => l.Length > 0);
    }

    private string Resolve(string path) => Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
}

/// <summary>
/// Histórico en Azure Blob Storage: cada fichero es un «append blob», al que se añaden bloques sin reescribirlo.
/// </summary>
internal sealed class BlobArchiveStore(BlobContainerClient container) : IArchiveStore
{
    /// <summary>Tamaño que se lee del final del blob para encontrar la última línea.</summary>
    private const int TailBytes = 4 * 1024 * 1024;

    private int containerReady;

    public async Task AppendLineAsync(string path, string line, CancellationToken cancellationToken)
    {
        await EnsureContainerAsync(cancellationToken);
        var blob = container.GetAppendBlobClient(path);
        await blob.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(line + "\n"));
        await blob.AppendBlockAsync(content, cancellationToken: cancellationToken);
    }

    public async Task<bool> ExistsAsync(string path, CancellationToken cancellationToken)
    {
        await EnsureContainerAsync(cancellationToken);
        return await container.GetAppendBlobClient(path).ExistsAsync(cancellationToken);
    }

    public async Task<string?> ReadLastLineAsync(string path, CancellationToken cancellationToken)
    {
        await EnsureContainerAsync(cancellationToken);
        var blob = container.GetAppendBlobClient(path);
        try
        {
            var size = (await blob.GetPropertiesAsync(cancellationToken: cancellationToken)).Value.ContentLength;
            if (size == 0)
            {
                return null;
            }
            var offset = Math.Max(0, size - TailBytes);
            var download = await blob.DownloadContentAsync(
                new Azure.Storage.Blobs.Models.BlobDownloadOptions { Range = new HttpRange(offset) }, cancellationToken);
            var text = download.Value.Content.ToString();
            return text.Split('\n', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    private async Task EnsureContainerAsync(CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref containerReady) == 1)
        {
            return;
        }
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        Volatile.Write(ref containerReady, 1);
    }
}
