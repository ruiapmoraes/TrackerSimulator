using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace TrackerSimulator.Contracts;

/// <summary>
/// Shared OpenTelemetry ActivitySource and Meter for distributed tracing and metrics.
/// </summary>
public static class TelemetryDiagnostics
{
    public const string ActivitySourceName = "TrackerSimulator.Telemetry";
    public const string MeterName = "TrackerSimulator.Metrics";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
    public static readonly Meter Meter = new(MeterName);
}
