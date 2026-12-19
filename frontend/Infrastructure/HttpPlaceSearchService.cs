using System.Text.Json;
using RouteMakerAppLaptop.Application;
using RouteMakerAppLaptop.Domain;

namespace RouteMakerAppLaptop.Infrastructure;

/// <summary>Google Places and geocoding adapter for the map search UI.</summary>
public sealed class HttpPlaceSearchService(HttpClient client, string? apiKey) : IPlaceSearchService
{
    private readonly HttpClient _client = client ?? throw new ArgumentNullException(nameof(client));

    public async Task<IReadOnlyList<string>> SuggestAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return Array.Empty<string>();
        EnsureConfigured();
        var uri = "https://maps.googleapis.com/maps/api/place/autocomplete/json?input=" +
            Uri.EscapeDataString(query.Trim()) + "&key=" + Uri.EscapeDataString(apiKey!);
        using var response = await _client.GetAsync(uri, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
        return doc.RootElement.TryGetProperty("predictions", out var predictions)
            ? predictions.EnumerateArray().Where(p => p.TryGetProperty("description", out _))
                .Select(p => p.GetProperty("description").GetString()).OfType<string>().ToArray()
            : Array.Empty<string>();
    }

    public async Task<Waypoint> GeocodeAsync(string address, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        EnsureConfigured();
        var uri = "https://maps.googleapis.com/maps/api/geocode/json?address=" +
            Uri.EscapeDataString(address.Trim()) + "&key=" + Uri.EscapeDataString(apiKey!);
        using var response = await _client.GetAsync(uri, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
        var results = doc.RootElement.GetProperty("results");
        if (results.GetArrayLength() == 0) throw new InvalidOperationException("Address could not be geocoded.");
        var location = results[0].GetProperty("geometry").GetProperty("location");
        return new Waypoint(location.GetProperty("lat").GetDouble(), location.GetProperty("lng").GetDouble(), address);
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Google Places API key is not configured.");
    }
}
