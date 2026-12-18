using System.Net.Http.Json;
using System.Text.Json;
using RouteMakerAppLaptop.Application;
using RouteMakerAppLaptop.Domain;
namespace RouteMakerAppLaptop.Infrastructure;
public sealed record RouteApiSettings(Uri BaseAddress, string? ApiKey)
{
    public const string DefaultBaseAddress = "https://fast-api.proudsmoke-d18b362c.swedencentral.azurecontainerapps.io/";
    public static RouteApiSettings FromEnvironment() => new(
        new Uri(Environment.GetEnvironmentVariable("ROUTE_API_BASE_URL") ?? DefaultBaseAddress),
        Environment.GetEnvironmentVariable("ROUTE_API_KEY"));
}
/// <summary>HTTP adapter owns request and response serialization.</summary>
public sealed class HttpRouteGateway(HttpClient client, RouteApiSettings settings) : IRouteGateway
{
    private readonly HttpClient _client = client ?? throw new ArgumentNullException(nameof(client));
    private readonly RouteApiSettings _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    public async Task<RoutePlan> GenerateAsync(RouteRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var strategy = RouteProfileStrategy.For(request.Mode);
        var coords = request.Waypoints.Select(p => new[] { p.Latitude, p.Longitude }).ToList();
        if (request.IsLoop && coords.Count > 1) coords.Add(coords[0]);
        var payload = new { waypoints = coords, target_distance_m = request.TargetDistanceMeters,
            profile = strategy.ApiProfile, loop = request.IsLoop, allowMotorways = request.AllowMotorways };
        using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(_settings.BaseAddress, "generate-route"))
        { Content = JsonContent.Create(payload) };
        if (!string.IsNullOrWhiteSpace(_settings.ApiKey)) message.Headers.TryAddWithoutValidation("X-API-Key", _settings.ApiKey);
        using var response = await _client.SendAsync(message, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        var root = doc.RootElement;
        var path = new List<Waypoint>();
        if (root.TryGetProperty("route", out var route) && route.ValueKind == JsonValueKind.Array)
            foreach (var pair in route.EnumerateArray())
                if (pair.ValueKind == JsonValueKind.Array && pair.GetArrayLength() >= 2)
                    path.Add(new Waypoint(pair[1].GetDouble(), pair[0].GetDouble()));
        return new RoutePlan(Number(root, "distance_m"), Number(root, "duration_s"), Number(root, "elevation_gain_m"),
            Number(root, "elevation_loss_m"), path.AsReadOnly(), Text(root, "gpx_file_url"), Text(root, "gmaps_url"));
    }
    private static double Number(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.TryGetDouble(out var d) ? d : 0;
    private static string? Text(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
