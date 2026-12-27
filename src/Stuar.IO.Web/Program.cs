using Microsoft.AspNetCore.Components.Web;
using Stuar.IO.Client;
using Stuar.IO.UI;
using Stuar.IO.Web.Components;
using Stuar.IO.UI.Legal;
using Stuar.IO.UI.Maps;
using Stuar.IO.Web.Maps;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var apiBaseUrl = builder.Configuration["StuarApi:BaseUrl"]
    ?? throw new InvalidOperationException("Falta la configuración 'StuarApi:BaseUrl'.");
builder.Services.AddStuarApiClient(new Uri(apiBaseUrl));
builder.Services.AddStuarUi(new StuarUiHost
{
    InteractiveRenderMode = RenderMode.InteractiveServer,
    MapDataOverHttp = true,
    IsDevelopment = builder.Environment.IsDevelopment(),
});

builder.Services.AddOptions<GoogleMapsOptions>()
    .Bind(builder.Configuration.GetSection(GoogleMapsOptions.SectionName));

builder.Services.AddOptions<LegalOptions>()
    .Bind(builder.Configuration.GetSection(LegalOptions.SectionName));

// Solo para JSON: los recursos estáticos ya se sirven precomprimidos.
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ["application/json"];
});

var app = builder.Build();

// Dominio principal (p. ej. stuar.io): las visitas a www.<dominio> se redirigen a él de forma permanente.
var canonicalHost = app.Configuration["CanonicalHost"];
if (!string.IsNullOrWhiteSpace(canonicalHost))
{
    app.Use(async (context, next) =>
    {
        if (string.Equals(context.Request.Host.Host, $"www.{canonicalHost}", StringComparison.OrdinalIgnoreCase))
        {
            var request = context.Request;
            context.Response.Redirect(
                $"https://{canonicalHost}{request.PathBase}{request.Path}{request.QueryString}", permanent: true);
            return;
        }
        await next();
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseResponseCompression();

app.MapStaticAssets();
app.MapHealthChecks("/health");
app.MapCoastMapEndpoints();
app.MapForecastMapEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(StuarUiHost).Assembly);

app.Run();
