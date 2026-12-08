using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.SignalR;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using TrackerSimulator.Contracts;
using TrackerSimulator.Web.Components;
using TrackerSimulator.Web.Hubs;
using TrackerSimulator.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, lc) => lc
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("TrackerSimulator.Web"))
    .WithTracing(tracing => tracing
        .AddSource(TelemetryDiagnostics.ActivitySourceName)
        .AddAspNetCoreInstrumentation()
        .AddConsoleExporter())
    .WithMetrics(metrics => metrics
        .AddMeter(TelemetryDiagnostics.MeterName)
        .AddAspNetCoreInstrumentation()
        .AddConsoleExporter());

builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSignalR();
builder.Services.AddSingleton<ITelemetryStore, InMemoryTelemetryStore>();

var packetsIngestedCounter = TelemetryDiagnostics.Meter.CreateCounter<long>("telemetry.ingested");

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseSerilogRequestLogging();
app.UseAntiforgery();
app.MapStaticAssets();

app.MapPost("/api/telemetry", async (
    TrackerTelemetry telemetry,
    ITelemetryStore store,
    IHubContext<TelemetryHub> hubContext,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(telemetry.DeviceId))
    {
        return Results.BadRequest(new { error = "DeviceId is required." });
    }

    using var activity = TelemetryDiagnostics.ActivitySource.StartActivity("telemetry.ingest");
    activity?.SetTag("tracker.device_id", telemetry.DeviceId);
    activity?.SetTag("tracker.sequence_number", telemetry.SequenceNumber);

    var state = store.Upsert(telemetry);
    packetsIngestedCounter.Add(1, new KeyValuePair<string, object?>("device_id", telemetry.DeviceId));

    await hubContext.Clients.All.SendAsync(
        TelemetryHub.TelemetryUpdatedMethod,
        state,
        cancellationToken);

    return Results.Accepted($"/api/telemetry/{telemetry.DeviceId}", new
    {
        telemetry.DeviceId,
        telemetry.SequenceNumber
    });
});

app.MapGet("/api/telemetry", (ITelemetryStore store) => Results.Ok(store.GetSnapshot()));

app.MapDelete("/api/telemetry/trails", (ITelemetryStore store) =>
{
    store.ClearTrails();
    return Results.NoContent();
});

app.MapHub<TelemetryHub>("/hubs/telemetry");

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
