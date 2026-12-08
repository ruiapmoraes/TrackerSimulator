using System.Collections.Concurrent;
using TrackerSimulator.Contracts;

namespace TrackerSimulator.Web.Services;

/// <summary>
/// Thread-safe in-memory store keeping the latest state and route trail for each tracker.
/// </summary>
public sealed class InMemoryTelemetryStore(int maxTrailPoints = 1000) : ITelemetryStore
{
    private readonly ConcurrentDictionary<string, DeviceHistory> _devices = new(StringComparer.OrdinalIgnoreCase);

    public event Action<DeviceTelemetryState>? TelemetryUpdated;

    public DeviceTelemetryState Upsert(TrackerTelemetry telemetry)
    {
        var history = _devices.GetOrAdd(telemetry.DeviceId, _ => new DeviceHistory(maxTrailPoints));
        var state = history.Update(telemetry, DateTimeOffset.UtcNow);

        TelemetryUpdated?.Invoke(state);
        return state;
    }

    public IReadOnlyList<DeviceTelemetryState> GetSnapshot()
    {
        return _devices.Values
            .Select(h => h.Snapshot())
            .OrderBy(s => s.Latest.DeviceId, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public void ClearTrails()
    {
        foreach (var history in _devices.Values)
        {
            history.ClearTrail();
        }
    }

    private sealed class DeviceHistory(int maxPoints)
    {
        private readonly Lock _sync = new();
        private readonly Queue<GeoPoint> _trail = new();
        private TrackerTelemetry? _latest;
        private GeoPoint? _lastPoint;
        private DateTimeOffset _receivedAtUtc;

        public DeviceTelemetryState Update(TrackerTelemetry telemetry, DateTimeOffset receivedAtUtc)
        {
            lock (_sync)
            {
                _latest = telemetry;
                _receivedAtUtc = receivedAtUtc;

                var point = new GeoPoint(
                    telemetry.Latitude,
                    telemetry.Longitude,
                    telemetry.AltitudeMeters,
                    telemetry.SequenceNumber,
                    telemetry.SpeedKmh,
                    telemetry.TimestampUtc,
                    telemetry.Address);

                if (_lastPoint is null ||
                    _lastPoint.Latitude != point.Latitude ||
                    _lastPoint.Longitude != point.Longitude)
                {
                    _trail.Enqueue(point);
                    _lastPoint = point;

                    while (_trail.Count > maxPoints)
                    {
                        _trail.Dequeue();
                    }
                }

                return new DeviceTelemetryState(_latest, _trail.ToArray(), _receivedAtUtc);
            }
        }

        public void ClearTrail()
        {
            lock (_sync)
            {
                _trail.Clear();
                if (_latest is not null)
                {
                    var current = new GeoPoint(
                        _latest.Latitude,
                        _latest.Longitude,
                        _latest.AltitudeMeters,
                        _latest.SequenceNumber,
                        _latest.SpeedKmh,
                        _latest.TimestampUtc,
                        _latest.Address);
                    _trail.Enqueue(current);
                    _lastPoint = current;
                }
                else
                {
                    _lastPoint = null;
                }
            }
        }

        public DeviceTelemetryState Snapshot()
        {
            lock (_sync)
            {
                return new DeviceTelemetryState(_latest!, _trail.ToArray(), _receivedAtUtc);
            }
        }
    }
}
