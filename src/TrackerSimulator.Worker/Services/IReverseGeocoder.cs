using TrackerSimulator.Contracts;

namespace TrackerSimulator.Worker.Services;

/// <summary>
/// Resolves street-level address details for geographic coordinates.
/// </summary>
public interface IReverseGeocoder
{
    Task<LocationAddress?> ReverseGeocodeAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken);
}
