using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using TrackerSimulator.Worker.Options;
using TrackerSimulator.Worker.Services;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace TrackerSimulator.Tests;

public sealed class OsrmRouteProviderTests
{
    [Fact]
    public async Task GetRouteAsync_ParsesGeoJsonCoordinatesInLatLonOrder()
    {
        const string json = """
        {
          "code": "Ok",
          "routes": [
            {
              "geometry": {
                "type": "LineString",
                "coordinates": [
                  [-46.633308, -23.550520],
                  [-46.634000, -23.551000],
                  [-46.635000, -23.552000]
                ]
              }
            }
          ]
        }
        """;

        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

        using var client = new HttpClient(handler);
        var options = MsOptions.Create(new SimulationOptions { OsrmBaseUrl = "https://router.project-osrm.org" });
        var provider = new OsrmRouteProvider(client, options, NullLogger<OsrmRouteProvider>.Instance);

        var route = await provider.GetRouteAsync(
            new RoutePoint(-23.550520, -46.633308),
            new RoutePoint(-23.552000, -46.635000),
            CancellationToken.None);

        Assert.Equal(3, route.Count);
        Assert.Equal(-23.550520, route[0].Latitude, precision: 6);
        Assert.Equal(-46.633308, route[0].Longitude, precision: 6);
        Assert.Equal(-23.552000, route[2].Latitude, precision: 6);
        Assert.Equal(-46.635000, route[2].Longitude, precision: 6);
    }

    [Fact]
    public async Task GetRouteAsync_WhenServerReturnsError_ReturnsEmptyListForFallback()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var client = new HttpClient(handler);
        var options = MsOptions.Create(new SimulationOptions());
        var provider = new OsrmRouteProvider(client, options, NullLogger<OsrmRouteProvider>.Instance);

        var route = await provider.GetRouteAsync(
            new RoutePoint(-23.550520, -46.633308),
            new RoutePoint(-23.552000, -46.635000),
            CancellationToken.None);

        Assert.Empty(route);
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
