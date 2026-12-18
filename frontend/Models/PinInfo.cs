using Microsoft.Maui.Controls.Maps;

namespace RouteMakerAppLaptop.Models;

/// <summary>
/// Encapsulates map-specific state for a waypoint. The MAUI Pin stays at the
/// presentation boundary, while location and highlight transitions are controlled here.
/// </summary>
internal sealed class PinInfo
{
    private readonly string _originalLabel;
    private bool _isHighlighted;

    public PinInfo(Pin pin, double latitude, double longitude)
    {
        Pin = pin ?? throw new ArgumentNullException(nameof(pin));
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude));
        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude));

        Latitude = latitude;
        Longitude = longitude;
        _originalLabel = pin.Label ?? string.Empty;
    }

    public Pin Pin { get; }
    public double Latitude { get; }
    public double Longitude { get; }
    public bool IsHighlighted => _isHighlighted;

    public void ToggleHighlight()
    {
        _isHighlighted = !_isHighlighted;
        Pin.Label = _isHighlighted ? $"★ {_originalLabel}" : _originalLabel;
    }
}
