namespace TrackerSimulator.Contracts;

/// <summary>
/// Structured street-level address resolved for a geographic coordinate.
/// </summary>
public sealed record LocationAddress(
    string? Street,
    string? Neighborhood,
    string? PostalCode,
    string? City);

/// <summary>
/// Represents a single telemetry packet emitted by a simulated GPS tracker.
/// </summary>
public sealed record TrackerTelemetry(
    string DeviceId,
    DateTimeOffset TimestampUtc,
    double Latitude,
    double Longitude,
    double AltitudeMeters,
    double SpeedKmh,
    double HeadingDegrees,
    bool IgnitionOn,
    int BatteryPercent,
    double OdometerKm,
    long SequenceNumber,
    LocationAddress? Address = null);
