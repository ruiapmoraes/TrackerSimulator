using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TrackerSimulator.Contracts;
using TrackerSimulator.Worker.Options;

namespace TrackerSimulator.Worker.Services;

/// <summary>
/// Resolves street, neighborhood, postal code, and city via OpenStreetMap Nominatim
/// with spatial grid caching and non-blocking 1 req/s rate limiting.
/// </summary>
public sealed class NominatimReverseGeocoder(
    HttpClient httpClient,
    IOptions<SimulationOptions> options,
    ILogger<NominatimReverseGeocoder> logger) : IReverseGeocoder
{
    private const double GridStepDegrees = 0.0005;
    private static readonly TimeSpan MinRequestInterval = TimeSpan.FromMilliseconds(1100);

    private readonly ConcurrentDictionary<(int LatBucket, int LonBucket), LocationAddress?> _cache = new();
    private readonly SemaphoreSlim _rateGate = new(1, 1);
    private DateTimeOffset _lastRequestUtc = DateTimeOffset.MinValue;

    public async Task<LocationAddress?> ReverseGeocodeAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        var bucket = ToBucket(latitude, longitude);
        if (_cache.TryGetValue(bucket, out var cached))
        {
            return cached;
        }

        if (!_rateGate.Wait(0))
        {
            return null;
        }

        try
        {
            if (_cache.TryGetValue(bucket, out cached))
            {
                return cached;
            }

            if (DateTimeOffset.UtcNow - _lastRequestUtc < MinRequestInterval)
            {
                return null;
            }

            _lastRequestUtc = DateTimeOffset.UtcNow;

            var baseUrl = options.Value.NominatimBaseUrl.TrimEnd('/');
            var url = string.Create(
                CultureInfo.InvariantCulture,
                $"{baseUrl}/reverse?format=jsonv2&lat={latitude:F6}&lon={longitude:F6}&addressdetails=1&accept-language=pt-BR");

            using var response = await httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogDebug("Nominatim returned HTTP {StatusCode}", (int)response.StatusCode);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var address = ParseAddress(doc.RootElement);
            _cache[bucket] = address;
            return address;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Reverse geocoding failed; continuing without address.");
            return null;
        }
        finally
        {
            _rateGate.Release();
        }
    }

    private static (int LatBucket, int LonBucket) ToBucket(double latitude, double longitude) =>
        ((int)Math.Round(latitude / GridStepDegrees), (int)Math.Round(longitude / GridStepDegrees));

    private static LocationAddress? ParseAddress(JsonElement root)
    {
        if (!root.TryGetProperty("address", out var addr) || addr.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var street = FirstNonEmpty(addr, "road", "pedestrian", "footway", "residential", "cycleway");
        var neighborhood = FirstNonEmpty(addr, "suburb", "neighbourhood", "quarter", "city_district");
        var postalCode = FirstNonEmpty(addr, "postcode");
        var city = FirstNonEmpty(addr, "city", "town", "village", "municipality");

        if (street is null && neighborhood is null && postalCode is null && city is null)
        {
            return null;
        }

        return new LocationAddress(street, neighborhood, postalCode, city);
    }

    private static string? FirstNonEmpty(JsonElement obj, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (obj.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                var value = prop.GetString()?.Trim();
                if (!string.IsNullOrEmpty(value))
                {
                    return value;
                }
            }
        }

        return null;
    }
}
