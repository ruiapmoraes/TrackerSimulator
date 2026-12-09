using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using TrackerSimulator.Contracts;
using TrackerSimulator.Worker.Options;
using TrackerSimulator.Worker.Services;
using TrackerSimulator.Worker.Workers;

namespace TrackerSimulator.Worker;

/// <summary>
/// Registers simulation options, HTTP clients, observability, and background workers.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddTrackerWorkerServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSerilog((sp, lc) => lc
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(sp)
            .Enrich.FromLogContext());

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("TrackerSimulator.Worker"))
            .WithTracing(tracing => tracing
                .AddSource(TelemetryDiagnostics.ActivitySourceName)
                .AddHttpClientInstrumentation()
                .AddConsoleExporter())
            .WithMetrics(metrics => metrics
                .AddMeter(TelemetryDiagnostics.MeterName)
                .AddHttpClientInstrumentation()
                .AddConsoleExporter());

        services
            .AddOptions<SimulationOptions>()
            .BindConfiguration(SimulationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<ITelemetryPublisher, HttpTelemetryPublisher>((sp, client) =>
        {
            var settings = sp.GetRequiredService<IOptions<SimulationOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(settings.HttpTimeoutSeconds);
        });

        services.AddHttpClient<IRouteProvider, OsrmRouteProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("TrackerSimulator/1.0");
        });

        services.AddHttpClient<IReverseGeocoder, NominatimReverseGeocoder>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(4);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("TrackerSimulator/1.0");
        });

        services.AddHostedService<TrackerSimulationWorker>();

        return services;
    }
}
