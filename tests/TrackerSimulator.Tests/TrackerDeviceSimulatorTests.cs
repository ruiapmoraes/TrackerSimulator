using TrackerSimulator.Worker.Services;

namespace TrackerSimulator.Tests;

public sealed class TrackerDeviceSimulatorTests
{
    [Fact]
    public void NextTelemetry_IncrementsSequenceAndKeepsValidCoordinates()
    {
        var simulator = new TrackerDeviceSimulator("TRK-0001", -23.550520, -46.633308, seed: 42);
        var startTime = new DateTimeOffset(2026, 11, 25, 18, 0, 0, TimeSpan.Zero);

        var first = simulator.NextTelemetry(TimeSpan.FromSeconds(2), startTime);
        var second = simulator.NextTelemetry(TimeSpan.FromSeconds(2), startTime.AddSeconds(2));

        Assert.Equal("TRK-0001", first.DeviceId);
        Assert.Equal(1, first.SequenceNumber);
        Assert.Equal(2, second.SequenceNumber);
        Assert.InRange(second.Latitude, -90.0, 90.0);
        Assert.InRange(second.Longitude, -180.0, 180.0);
        Assert.InRange(second.AltitudeMeters, 0.0, 3000.0);
        Assert.InRange(second.BatteryPercent, 0, 100);
        Assert.True(second.OdometerKm >= first.OdometerKm);
    }

    [Fact]
    public void NextTelemetry_IncreasesOdometerWhenMoving()
    {
        var simulator = new TrackerDeviceSimulator("TRK-0002", -23.550520, -46.633308, seed: 7);

        var previous = simulator.NextTelemetry(TimeSpan.FromSeconds(10));
        var moved = false;

        for (var i = 0; i < 20; i++)
        {
            var current = simulator.NextTelemetry(TimeSpan.FromSeconds(10));
            if (current.OdometerKm > previous.OdometerKm)
            {
                moved = true;
                break;
            }
            previous = current;
        }

        Assert.True(moved);
    }

    [Fact]
    public void NextTelemetry_WithAssignedRoute_FollowsWaypointsAlongSegment()
    {
        var simulator = new TrackerDeviceSimulator("TRK-0003", -23.5500, -46.6300, seed: 1);
        simulator.SetRoute(
        [
            new RoutePoint(-23.5500, -46.6300),
            new RoutePoint(-23.5400, -46.6300) // Due north
        ]);

        var movedNorth = false;
        for (var i = 0; i < 10; i++)
        {
            var packet = simulator.NextTelemetry(TimeSpan.FromSeconds(5));
            if (packet.IgnitionOn && packet.SpeedKmh > 0)
            {
                Assert.True(packet.Latitude > -23.5500);
                Assert.Equal(-46.6300, packet.Longitude, precision: 4);
                Assert.InRange(packet.HeadingDegrees, 0.0, 1.0);
                movedNorth = true;
                break;
            }
        }

        Assert.True(movedNorth);
    }
}
