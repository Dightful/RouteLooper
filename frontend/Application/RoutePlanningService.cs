using RouteMakerAppLaptop.Domain;
namespace RouteMakerAppLaptop.Application;
public interface IRouteGateway
{ Task<RoutePlan> GenerateAsync(RouteRequest request, CancellationToken cancellationToken = default); }
public interface IPlaceSearchService
{
    Task<IReadOnlyList<string>> SuggestAsync(string query, CancellationToken cancellationToken = default);
    Task<Waypoint> GeocodeAsync(string address, CancellationToken cancellationToken = default);
}
public interface ILocationProvider
{ Task<Waypoint?> GetCurrentLocationAsync(CancellationToken cancellationToken = default); }

/// <summary>Application use case; HTTP is behind the gateway port.</summary>
public sealed class RoutePlanningService(IRouteGateway gateway)
{
    private readonly IRouteGateway _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
    public Task<RoutePlan> GenerateAsync(RouteRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        _ = RouteProfileStrategy.For(request.Mode);
        return _gateway.GenerateAsync(request, cancellationToken);
    }
}
