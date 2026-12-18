using System.Net;
using System.Text;
using RouteMakerAppLaptop.Application;
using RouteMakerAppLaptop.Domain;
using RouteMakerAppLaptop.Infrastructure;
namespace RouteMakerAppLaptop.Tests;
public sealed class RouteTests
{
    [Theory][InlineData(-90.1, 0)][InlineData(90.1, 0)][InlineData(0, -180.1)][InlineData(0, 180.1)]
    public void Waypoint_rejects_invalid_coordinates(double lat, double lon) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Waypoint(lat, lon));
    [Theory][InlineData(DistanceUnit.Miles, 1, 1609.344)][InlineData(DistanceUnit.Kilometers, 2, 2000)]
    [InlineData(DistanceUnit.Feet, 100, 30.48)]
    public void Unit_conversion_round_trips(DistanceUnit unit, double amount, double meters)
    { Assert.Equal(meters, unit.ToMeters(amount), 3); Assert.Equal(amount, unit.FromMeters(meters), 3); }
    [Fact]
    public void Request_encapsulates_points_and_restricts_motorways_to_driving()
    {
        var source = new List<Waypoint> { new(51.5, -.1) };
        var request = new RouteRequest(source, TransportMode.Cycling, true, allowMotorways: true);
        source.Clear(); Assert.Single(request.Waypoints); Assert.False(request.AllowMotorways);
    }
    [Theory][InlineData(TransportMode.Walking, "foot")][InlineData(TransportMode.Cycling, "bike")]
    [InlineData(TransportMode.Driving, "car")]
    public void Profile_strategy_is_polymorphic(TransportMode mode, string apiName) =>
        Assert.Equal(apiName, RouteProfileStrategy.For(mode).ApiProfile);
    [Fact]
    public async Task Planning_service_delegates_to_gateway()
    {
        var gateway = new FakeGateway(); var service = new RoutePlanningService(gateway);
        var request = new RouteRequest([new Waypoint(51.5, -.1)], TransportMode.Walking, false);
        await service.GenerateAsync(request); Assert.Same(request, gateway.Request);
    }
    [Fact]
    public async Task Http_gateway_maps_json_to_domain_plan()
    {
        var gateway = new HttpRouteGateway(new HttpClient(new FakeHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new StringContent("{\"distance_m\":1234,\"duration_s\":500,\"elevation_gain_m\":42,\"elevation_loss_m\":31,\"route\":[[-0.1,51.5]],\"gpx_file_url\":\"route.gpx\"}", Encoding.UTF8, "application/json") }))),
            new RouteApiSettings(new Uri("https://example.test/"), "test"));
        var plan = await gateway.GenerateAsync(new RouteRequest([new Waypoint(51.5, -.1)], TransportMode.Driving, true, allowMotorways: true));
        Assert.Equal(1234, plan.DistanceMeters); Assert.Equal(51.5, plan.Geometry[0].Latitude); Assert.Equal("route.gpx", plan.GpxPath);
    }
    [Fact]
    public async Task Http_gateway_propagates_server_failure()
    {
        var gateway = new HttpRouteGateway(new HttpClient(new FakeHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)))),
            new RouteApiSettings(new Uri("https://example.test/"), null));
        await Assert.ThrowsAsync<HttpRequestException>(() => gateway.GenerateAsync(new RouteRequest([new Waypoint(0, 0)], TransportMode.Walking, false)));
    }
    private sealed class FakeGateway : IRouteGateway
    {
        public RouteRequest? Request { get; private set; }
        public Task<RoutePlan> GenerateAsync(RouteRequest request, CancellationToken cancellationToken = default)
        { Request = request; return Task.FromResult(new RoutePlan(100, 60, 1, 1, request.Waypoints, null, null)); }
    }
    private sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> action) : HttpMessageHandler
    { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) => action(request, token); }
}
