using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Asl3Saytime.Config;

namespace Asl3Saytime.Weather;

internal sealed class LocationResolver
{
    private static readonly Regex IcaoPattern = new("^[A-Za-z]{4}$", RegexOptions.Compiled);
    private readonly IHttpFetcher _http;

    public LocationResolver(IHttpFetcher http)
    {
        _http = http;
    }

    public async Task<GeoPoint> ResolveAsync(SaytimeConfig config, CancellationToken cancellationToken)
    {
        if (GeoPoint.TryParse(config.Location, out var coordinates))
        {
            return coordinates.Rounded();
        }

        if (IcaoPattern.IsMatch(config.Location))
        {
            var station = await TryResolveIcaoAsync(config.Location, cancellationToken).ConfigureAwait(false);
            if (station is not null)
            {
                return station.Value.Rounded();
            }
        }

        return (await GeocodeAsync(config.Location, config.CountryCode, cancellationToken).ConfigureAwait(false)).Rounded();
    }

    private async Task<GeoPoint?> TryResolveIcaoAsync(string icao, CancellationToken cancellationToken)
    {
        var uri = new Uri($"https://aviationweather.gov/api/data/stationinfo?ids={Uri.EscapeDataString(icao.ToUpperInvariant())}&format=json");
        var response = await _http.GetAsync(uri, null, cancellationToken).ConfigureAwait(false);
        if (!response.Success || string.IsNullOrWhiteSpace(response.Body))
        {
            return null;
        }

        using var document = JsonDocument.Parse(response.Body);
        if (document.RootElement.ValueKind != JsonValueKind.Array || document.RootElement.GetArrayLength() == 0)
        {
            return null;
        }

        var station = document.RootElement[0];
        if (!TryReadDouble(station, "lat", out var lat) || !TryReadDouble(station, "lon", out var lon))
        {
            return null;
        }

        return new GeoPoint(lat, lon);
    }

    private async Task<GeoPoint> GeocodeAsync(string location, string countryCode, CancellationToken cancellationToken)
    {
        var query = $"name={Uri.EscapeDataString(location)}&count=1&language=en&format=json";
        if (!string.IsNullOrWhiteSpace(countryCode))
        {
            query += $"&countryCode={Uri.EscapeDataString(countryCode)}";
        }

        var uri = new Uri($"https://geocoding-api.open-meteo.com/v1/search?{query}");
        var response = await _http.GetAsync(uri, null, cancellationToken).ConfigureAwait(false);
        if (!response.Success)
        {
            throw new InvalidOperationException($"Geocoding failed with HTTP {response.StatusCode}.");
        }

        using var document = JsonDocument.Parse(response.Body);
        if (!document.RootElement.TryGetProperty("results", out var results) ||
            results.ValueKind != JsonValueKind.Array ||
            results.GetArrayLength() == 0)
        {
            throw new InvalidOperationException($"No geocoding match for '{location}'.");
        }

        var first = results[0];
        if (!TryReadDouble(first, "latitude", out var lat) || !TryReadDouble(first, "longitude", out var lon))
        {
            throw new InvalidOperationException($"Geocoding match for '{location}' did not include coordinates.");
        }

        return new GeoPoint(lat, lon);
    }

    private static bool TryReadDouble(JsonElement element, string name, out double value)
    {
        value = 0;
        if (!element.TryGetProperty(name, out var property))
        {
            return false;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out value))
        {
            return true;
        }

        return property.ValueKind == JsonValueKind.String &&
               double.TryParse(property.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
