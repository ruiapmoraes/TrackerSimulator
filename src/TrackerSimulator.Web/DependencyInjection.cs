using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using TrackerSimulator.Contracts;
using TrackerSimulator.Web.Endpoints;
using TrackerSimulator.Web.Services;

namespace TrackerSimulator.Web;

/// <summary>
/// Registers presentation, real-time, storage, and observability services for the web host.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddTelemetryWebServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSerilog((sp, lc) => lc
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(sp)
            .Enrich.FromLogContext());

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("TrackerSimulator.Web"))
            .WithTracing(tracing => tracing
                .AddSource(TelemetryDiagnostics.ActivitySourceName)
                .AddAspNetCoreInstrumentation()
                .AddConsoleExporter())
            .WithMetrics(metrics => metrics
                .AddMeter(TelemetryDiagnostics.MeterName)
                .AddAspNetCoreInstrumentation()
                .AddConsoleExporter());

        services
            .AddRazorComponents()
            .AddInteractiveServerComponents();

        services.AddSignalR();
        services.AddSingleton<ITelemetryStore, InMemoryTelemetryStore>();
        services.AddEndpoints(typeof(DependencyInjection).Assembly);

        return services;
    }
}
