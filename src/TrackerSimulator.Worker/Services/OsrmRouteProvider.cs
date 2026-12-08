using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TrackerSimulator.Worker.Options;

namespace TrackerSimulator.Worker.Services;

/// <summary>
/// Fetches driving route geometries from an OSRM server (GeoJSON format).
/// </summary>
public sealed class OsrmRouteProvider(
    HttpClient httpClient,
    IOptions<SimulationOptions> options,
    ILogger<OsrmRouteProvider> logger) : IRouteProvider
{
    public async Task<IReadOnlyList<RoutePoint>> GetRouteAsync(
        RoutePoint origin,
        RoutePoint destination,
        CancellationToken cancellationToken)
    {
        var baseUrl = options.Value.OsrmBaseUrl.TrimEnd('/');
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"{baseUrl}/route/v1/driving/{origin.Longitude:F6},{origin.Latitude:F6};{destination.Longitude:F6},{destination.Latitude:F6}?overview=full&geometries=geojson");

        try
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("OSRM returned HTTP {StatusCode} for route request.", (int)response.StatusCode);
                return [];
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            if (!document.RootElement.TryGetProperty("routes", out var routes) ||
                routes.ValueKind != JsonValueKind.Array ||
                routes.GetArrayLength() == 0)
            {
                return [];
            }

            var firstRoute = routes[0];
            if (!firstRoute.TryGetProperty("geometry", out var geometry) ||
                !geometry.TryGetProperty("coordinates", out var coordinates) ||
                coordinates.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var points = new List<RoutePoint>(coordinates.GetArrayLength());
            foreach (var coord in coordinates.EnumerateArray())
            {
                if (coord.ValueKind == JsonValueKind.Array && coord.GetArrayLength() >= 2)
                {
                    var lon = coord[0].GetDouble();
                    var lat = coord[1].GetDouble();
                    points.Add(new RoutePoint(lat, lon));
                }
            }

            return points;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to fetch OSRM route; falling back to free-heading simulation.");
            return [];
        }
    }
}
