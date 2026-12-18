namespace RouteMakerAppLaptop.Domain;
public sealed record Waypoint
{
    public Waypoint(double latitude, double longitude, string? label = null)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(latitude));
        if (!double.IsFinite(longitude) || longitude is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(longitude));
        Latitude = latitude; Longitude = longitude;
        Label = string.IsNullOrWhiteSpace(label) ? "Waypoint" : label.Trim();
    }
    public double Latitude { get; }
    public double Longitude { get; }
    public string Label { get; }
}
public enum TransportMode { Walking, Cycling, Driving }
public enum DistanceUnit { Meters, Kilometers, Miles, Feet }
public static class DistanceUnitExtensions
{
    public static double ToMeters(this DistanceUnit unit, double value)
    {
        if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        return unit switch { DistanceUnit.Meters => value, DistanceUnit.Kilometers => value * 1000,
            DistanceUnit.Miles => value * 1609.344, DistanceUnit.Feet => value * 0.3048,
            _ => throw new ArgumentOutOfRangeException(nameof(unit)) };
    }
    public static double FromMeters(this DistanceUnit unit, double value) => unit switch
    { DistanceUnit.Meters => value, DistanceUnit.Kilometers => value / 1000,
      DistanceUnit.Miles => value / 1609.344, DistanceUnit.Feet => value / 0.3048,
      _ => throw new ArgumentOutOfRangeException(nameof(unit)) };
    public static string Abbreviation(this DistanceUnit unit) => unit switch
    { DistanceUnit.Meters => "m", DistanceUnit.Kilometers => "km", DistanceUnit.Miles => "mi",
      DistanceUnit.Feet => "ft", _ => throw new ArgumentOutOfRangeException(nameof(unit)) };
}
public abstract class RouteProfileStrategy
{
    public abstract TransportMode Mode { get; }
    public abstract string ApiProfile { get; }
    public abstract string NavigationMode { get; }
    public static RouteProfileStrategy For(TransportMode mode) => mode switch
    { TransportMode.Walking => Walk.Instance, TransportMode.Cycling => Cycle.Instance,
      TransportMode.Driving => Drive.Instance, _ => throw new ArgumentOutOfRangeException(nameof(mode)) };
    private sealed class Walk : RouteProfileStrategy
    { public static readonly Walk Instance = new(); public override TransportMode Mode => TransportMode.Walking;
      public override string ApiProfile => "foot"; public override string NavigationMode => "walking"; }
    private sealed class Cycle : RouteProfileStrategy
    { public static readonly Cycle Instance = new(); public override TransportMode Mode => TransportMode.Cycling;
      public override string ApiProfile => "bike"; public override string NavigationMode => "bicycling"; }
    private sealed class Drive : RouteProfileStrategy
    { public static readonly Drive Instance = new(); public override TransportMode Mode => TransportMode.Driving;
      public override string ApiProfile => "car"; public override string NavigationMode => "driving"; }
}
public sealed record RouteRequest
{
    public RouteRequest(IEnumerable<Waypoint> waypoints, TransportMode mode, bool isLoop,
        double? targetDistanceMeters = null, bool allowMotorways = false)
    {
        ArgumentNullException.ThrowIfNull(waypoints);
        var items = waypoints.ToArray();
        if (items.Length == 0 || items.Any(p => p is null)) throw new ArgumentException("At least one valid waypoint is required.", nameof(waypoints));
        if (targetDistanceMeters is < 0 || (targetDistanceMeters.HasValue && !double.IsFinite(targetDistanceMeters.Value)))
            throw new ArgumentOutOfRangeException(nameof(targetDistanceMeters));
        Waypoints = Array.AsReadOnly(items); Mode = mode; IsLoop = isLoop;
        TargetDistanceMeters = targetDistanceMeters; AllowMotorways = mode == TransportMode.Driving && allowMotorways;
    }
    public IReadOnlyList<Waypoint> Waypoints { get; }
    public TransportMode Mode { get; }
    public bool IsLoop { get; }
    public double? TargetDistanceMeters { get; }
    public bool AllowMotorways { get; }
}
public sealed record RoutePlan(double DistanceMeters, double DurationSeconds, double ElevationGainMeters,
    double ElevationLossMeters, IReadOnlyList<Waypoint> Geometry, string? GpxPath, string? GoogleMapsUrl);
