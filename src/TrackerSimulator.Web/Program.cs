using Serilog;
using TrackerSimulator.Web;
using TrackerSimulator.Web.Components;
using TrackerSimulator.Web.Endpoints;
using TrackerSimulator.Web.Hubs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddTelemetryWebServices(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseSerilogRequestLogging();
app.UseAntiforgery();
app.MapStaticAssets();

app.MapEndpoints();
app.MapHub<TelemetryHub>("/hubs/telemetry");
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
