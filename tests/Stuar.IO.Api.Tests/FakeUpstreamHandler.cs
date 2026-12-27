using System.Net;
using System.Text;

namespace Stuar.IO.Api.Tests;

/// <summary>Simula una API externa: devuelve el fichero de Fixtures asociado al final de la ruta pedida.</summary>
internal sealed class FakeUpstreamHandler(IReadOnlyDictionary<string, string> fixturesByPath, HttpStatusCode status = HttpStatusCode.OK)
    : HttpMessageHandler
{
    public FakeUpstreamHandler(string fixture, HttpStatusCode status = HttpStatusCode.OK)
        : this(new Dictionary<string, string> { [""] = fixture }, status)
    {
    }

    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>Estado de las siguientes respuestas; se puede cambiar para simular una caída de la fuente.</summary>
    public HttpStatusCode Status { get; set; } = status;

    /// <summary>Cabeceras añadidas a todas las respuestas correctas (p. ej. Set-Cookie).</summary>
    public Dictionary<string, string> ResponseHeaders { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        if (Status != HttpStatusCode.OK)
        {
            return Task.FromResult(new HttpResponseMessage(Status));
        }

        var path = request.RequestUri!.AbsolutePath;
        var fixture = fixturesByPath.FirstOrDefault(f => f.Key.Length > 0 && path.EndsWith(f.Key, StringComparison.Ordinal)).Value
                      ?? fixturesByPath.GetValueOrDefault("")
                      ?? throw new InvalidOperationException($"Sin fixture para {path}");

        var body = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var mediaType = fixture.EndsWith(".html", StringComparison.Ordinal) ? "text/html" : "application/json";
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, mediaType)
        };
        foreach (var (name, value) in ResponseHeaders)
        {
            response.Headers.TryAddWithoutValidation(name, value);
        }
        return Task.FromResult(response);
    }
}
