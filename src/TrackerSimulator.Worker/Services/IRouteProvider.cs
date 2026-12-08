namespace TrackerSimulator.Worker.Services;

public sealed record RoutePoint(double Latitude, double Longitude);

/// <summary>
/// Resolves real-world road waypoints between an origin and destination.
/// </summary>
public interface IRouteProvider
{
    Task<IReadOnlyList<RoutePoint>> GetRouteAsync(
        RoutePoint origin,
        RoutePoint destination,
        CancellationToken cancellationToken);
}
