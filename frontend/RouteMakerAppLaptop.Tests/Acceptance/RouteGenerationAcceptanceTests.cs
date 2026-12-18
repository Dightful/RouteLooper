using RouteMakerAppLaptop.Application;
using RouteMakerAppLaptop.Domain;

namespace RouteMakerAppLaptop.Tests.Acceptance;

public sealed class RouteGenerationAcceptanceTests
{
    [Fact]
    public async Task Loop_route_request_returns_geometry_and_export_link()
    {
        var planner = new RoutePlanningService(new PredictableGateway());
        var request = new RouteRequest(
            [new Waypoint(51.5, -0.1, "Start"), new Waypoint(51.6, -0.2, "Turn")],
            TransportMode.Cycling, isLoop: true, targetDistanceMeters: 5000);

        var route = await planner.GenerateAsync(request);

        Assert.Equal(5400, route.DistanceMeters);
        Assert.Equal(3, route.Geometry.Count);
        Assert.Equal("generated/route.gpx", route.GpxPath);
        Assert.Equal("https://maps.example/route", route.GoogleMapsUrl);
    }

    private sealed class PredictableGateway : IRouteGateway
    {
        public Task<RoutePlan> GenerateAsync(RouteRequest request, CancellationToken cancellationToken = default)
        {
            Assert.True(request.IsLoop);
            return Task.FromResult(new RoutePlan(5400, 1800, 92, 88,
                [request.Waypoints[0], request.Waypoints[1], request.Waypoints[0]],
                "generated/route.gpx", "https://maps.example/route"));
        }
    }
}
