using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Stuar.IO.Api.Coast.PescaDeGalicia;

/// <summary>
/// Cliente del visor público de cuadrículas de Pesca de Galicia. El visor pide los datos con POST protegidos por
/// el token CSRF de la sesión, así que primero se abre la página del visor para obtener la cookie y el token.
/// </summary>
internal sealed partial class PescaDeGaliciaClient(HttpClient http)
{
    private const string ViewerPath = "ubicacion-cuadriculas/visor";
    private const string GridsPath = "ubicacion-cuadriculas/cargar-mapa";
    private const string PolygonsPath = "ubicacion-cuadriculas/cargar-poligonos";

    /// <summary>Sin filtros: todas las provincias, rías, polígonos y cuadrículas.</summary>
    private static readonly object NoFilters = new
    {
        provincias = Array.Empty<string>(),
        rias = Array.Empty<string>(),
        poligonos = Array.Empty<string>(),
        cuadricula = "",
        ocupadas = Array.Empty<string>(),
    };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public async Task<(IReadOnlyList<PgGridFeature> Grids, IReadOnlyList<PgPolygonFeature> Polygons)> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var session = await OpenSessionAsync(cancellationToken);
        var grids = await PostAsync<PgGridCollection>(GridsPath, session, cancellationToken);
        var polygons = await PostAsync<PgPolygonCollection>(PolygonsPath, session, cancellationToken);
        return (grids?.Features ?? [], polygons?.Features ?? []);
    }

    private async Task<Session> OpenSessionAsync(CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(ViewerPath, cancellationToken);
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        var token = CsrfInput().Match(html) is { Success: true } m
            ? m.Groups["token"].Value
            : throw new HttpRequestException("El visor de cuadrículas no ha devuelto el token CSRF.");

        // Solo el par nombre=valor de cada cookie; los atributos (Path, HttpOnly…) no se reenvían.
        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values)
            ? string.Join("; ", values.Select(v => v.Split(';', 2)[0].Trim()))
            : "";

        return new Session(token, cookies);
    }

    private async Task<T?> PostAsync<T>(string path, Session session, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(NoFilters),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("X-CSRF-TOKEN", session.CsrfToken);
        if (session.Cookies.Length > 0)
        {
            request.Headers.Add("Cookie", session.Cookies);
        }

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
    }

    private sealed record Session(string CsrfToken, string Cookies);

    [GeneratedRegex(@"<input[^>]*name=""_csrf""[^>]*value=""(?<token>[^""]+)""|<input[^>]*value=""(?<token>[^""]+)""[^>]*name=""_csrf""", RegexOptions.IgnoreCase)]
    private static partial Regex CsrfInput();
}
