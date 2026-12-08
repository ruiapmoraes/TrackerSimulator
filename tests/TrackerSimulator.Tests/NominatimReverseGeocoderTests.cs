using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using TrackerSimulator.Worker.Options;
using TrackerSimulator.Worker.Services;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace TrackerSimulator.Tests;

public sealed class NominatimReverseGeocoderTests
{
    [Fact]
    public async Task ReverseGeocodeAsync_ParsesAddressAndCachesNearbyCoordinates()
    {
        const string json = """
        {
          "address": {
            "road": "Avenida Paulista",
            "suburb": "Bela Vista",
            "postcode": "01310-100",
            "city": "São Paulo"
          }
        }
        """;

        var callCount = 0;
        var handler = new StubHttpMessageHandler(_ =>
        {
            callCount++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        });

        using var client = new HttpClient(handler);
        var options = MsOptions.Create(new SimulationOptions { NominatimBaseUrl = "https://nominatim.openstreetmap.org" });
        var geocoder = new NominatimReverseGeocoder(client, options, NullLogger<NominatimReverseGeocoder>.Instance);

        var first = await geocoder.ReverseGeocodeAsync(-23.561414, -46.655881, CancellationToken.None);
        var second = await geocoder.ReverseGeocodeAsync(-23.561420, -46.655890, CancellationToken.None);

        Assert.NotNull(first);
        Assert.Equal("Avenida Paulista", first.Street);
        Assert.Equal("Bela Vista", first.Neighborhood);
        Assert.Equal("01310-100", first.PostalCode);
        Assert.Equal("São Paulo", first.City);
        Assert.Equal(first, second);
        Assert.Equal(1, callCount);
    }

    [Fact]
    public async Task ReverseGeocodeAsync_WhenServerFails_ReturnsNullGracefully()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));
        using var client = new HttpClient(handler);
        var options = MsOptions.Create(new SimulationOptions());
        var geocoder = new NominatimReverseGeocoder(client, options, NullLogger<NominatimReverseGeocoder>.Instance);

        var result = await geocoder.ReverseGeocodeAsync(-23.561414, -46.655881, CancellationToken.None);

        Assert.Null(result);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
