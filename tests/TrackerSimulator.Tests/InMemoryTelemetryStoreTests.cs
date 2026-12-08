using TrackerSimulator.Contracts;
using TrackerSimulator.Web.Services;

namespace TrackerSimulator.Tests;

public sealed class InMemoryTelemetryStoreTests
{
    [Fact]
    public void Upsert_CapsTrailLengthAndPublishesEvent()
    {
        var store = new InMemoryTelemetryStore(maxTrailPoints: 3);
        DeviceTelemetryState? lastEvent = null;
        store.TelemetryUpdated += state => lastEvent = state;

        for (var i = 1; i <= 5; i++)
        {
            store.Upsert(new TrackerTelemetry(
                DeviceId: "TRK-0001",
                TimestampUtc: DateTimeOffset.UtcNow,
                Latitude: -23.55 + i * 0.001,
                Longitude: -46.63 + i * 0.001,
                AltitudeMeters: 750 + i * 2,
                SpeedKmh: 50,
                HeadingDegrees: 90,
                IgnitionOn: true,
                BatteryPercent: 90,
                OdometerKm: 1000 + i,
                SequenceNumber: i));
        }

        var snapshot = store.GetSnapshot();
        var device = Assert.Single(snapshot);
        Assert.Equal(5, device.Latest.SequenceNumber);
        Assert.Equal(3, device.Trail.Count);
        Assert.Equal(756, device.Trail[0].AltitudeMeters);
        Assert.Equal(3, device.Trail[0].SequenceNumber);
        Assert.Equal(760, device.Trail[^1].AltitudeMeters);
        Assert.Equal(5, device.Trail[^1].SequenceNumber);
        Assert.NotNull(lastEvent);
        Assert.Equal(5, lastEvent.Latest.SequenceNumber);
    }

    [Fact]
    public void Upsert_SkipsDuplicateConsecutiveCoordinates_AndClearTrailsKeepsOnlyCurrentPoint()
    {
        var store = new InMemoryTelemetryStore(maxTrailPoints: 100);

        for (var i = 1; i <= 3; i++)
        {
            store.Upsert(new TrackerTelemetry(
                DeviceId: "TRK-0001",
                TimestampUtc: DateTimeOffset.UtcNow,
                Latitude: -23.5500,
                Longitude: -46.6300,
                AltitudeMeters: 760.0,
                SpeedKmh: 0,
                HeadingDegrees: 0,
                IgnitionOn: false,
                BatteryPercent: 90,
                OdometerKm: 1000,
                SequenceNumber: i));
        }

        store.Upsert(new TrackerTelemetry(
            DeviceId: "TRK-0001",
            TimestampUtc: DateTimeOffset.UtcNow,
            Latitude: -23.5510,
            Longitude: -46.6310,
            AltitudeMeters: 765.5,
            SpeedKmh: 40,
            HeadingDegrees: 90,
            IgnitionOn: true,
            BatteryPercent: 90,
            OdometerKm: 1000.2,
            SequenceNumber: 4));

        var device = Assert.Single(store.GetSnapshot());
        Assert.Equal(2, device.Trail.Count);

        store.ClearTrails();

        var clearedDevice = Assert.Single(store.GetSnapshot());
        var onlyPoint = Assert.Single(clearedDevice.Trail);
        Assert.Equal(-23.5510, onlyPoint.Latitude);
        Assert.Equal(-46.6310, onlyPoint.Longitude);
    }
}
