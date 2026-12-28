using Stuar.IO.Api.Archive;
using Stuar.IO.Api.Coast;
using Stuar.IO.Api.Forecast;
using Stuar.IO.Api.Observation;
using Stuar.IO.Api.Rias;
using Stuar.IO.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.ConfigureHttpJsonOptions(options => StuarJson.Configure(options.SerializerOptions));

builder.Services.AddSingleton<IRiaRepository, InMemoryRiaRepository>();
builder.Services.AddObservation();
builder.Services.AddCoast();
builder.Services.AddForecast();
builder.Services.AddArchive(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();

app.MapHealthChecks("/health");
app.MapRiaEndpoints();
app.MapObservationEndpoints();
app.MapCoastEndpoints();
app.MapForecastEndpoints();

app.Run();
