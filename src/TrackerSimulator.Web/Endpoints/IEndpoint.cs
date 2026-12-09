namespace TrackerSimulator.Web.Endpoints;

/// <summary>
/// Defines a modular Minimal API endpoint group discovered and mapped automatically at startup.
/// </summary>
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
