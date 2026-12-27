using Stuar.IO.Client;
using Stuar.IO.Web.Components;
using Stuar.IO.Web.Legal;
using Stuar.IO.Web.Maps;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var apiBaseUrl = builder.Configuration["StuarApi:BaseUrl"]
    ?? throw new InvalidOperationException("Falta la configuración 'StuarApi:BaseUrl'.");
builder.Services.AddStuarApiClient(new Uri(apiBaseUrl));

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
    .AddInteractiveServerRenderMode();

app.Run();
