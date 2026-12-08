using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using TrackerSimulator.Contracts;
using TrackerSimulator.Worker.Options;
using TrackerSimulator.Worker.Services;
using TrackerSimulator.Worker.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((services, lc) => lc
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("TrackerSimulator.Worker"))
    .WithTracing(tracing => tracing
        .AddSource(TelemetryDiagnostics.ActivitySourceName)
        .AddHttpClientInstrumentation()
        .AddConsoleExporter())
    .WithMetrics(metrics => metrics
        .AddMeter(TelemetryDiagnostics.MeterName)
        .AddHttpClientInstrumentation()
        .AddConsoleExporter());

builder.Services
    .AddOptions<SimulationOptions>()
    .BindConfiguration(SimulationOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<ITelemetryPublisher, HttpTelemetryPublisher>((sp, client) =>
{
    var settings = sp.GetRequiredService<IOptions<SimulationOptions>>().Value;
    client.Timeout = TimeSpan.FromSeconds(settings.HttpTimeoutSeconds);
});

builder.Services.AddHttpClient<IRouteProvider, OsrmRouteProvider>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(5);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("TrackerSimulator/1.0");
});

builder.Services.AddHttpClient<IReverseGeocoder, NominatimReverseGeocoder>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(4);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("TrackerSimulator/1.0");
});

builder.Services.AddHostedService<TrackerSimulationWorker>();

var host = builder.Build();
await host.RunAsync();
