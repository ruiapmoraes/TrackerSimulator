using TrackerSimulator.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddTrackerWorkerServices(builder.Configuration);

var host = builder.Build();
await host.RunAsync();
