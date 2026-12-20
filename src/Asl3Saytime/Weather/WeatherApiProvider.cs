using System.Globalization;
using System.Text.Json;
using Asl3Saytime.Config;

namespace Asl3Saytime.Weather;

internal sealed class WeatherApiProvider : IWeatherProvider
{
    private readonly IHttpFetcher _http;

    public WeatherApiProvider(IHttpFetcher http)
    {
        _http = http;
    }

    public string Name => "weatherapi";

    public async Task<WeatherReading> GetCurrentAsync(SaytimeConfig config, GeoPoint location, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(config.WeatherApiKey))
        {
            throw new InvalidOperationException("WeatherApiKey is required when WeatherProvider is weatherapi.");
        }

        var uri = new Uri(
            "https://api.weatherapi.com/v1/current.json" +
            $"?key={Uri.EscapeDataString(config.WeatherApiKey)}" +
            $"&q={Uri.EscapeDataString(location.ToQuery())}" +
            "&aqi=no");

        var response = await _http.GetAsync(uri, null, cancellationToken).ConfigureAwait(false);
        if (!response.Success)
        {
            throw new InvalidOperationException($"WeatherAPI request failed with HTTP {response.StatusCode}.");
        }

        return Parse(response.Body, DateTimeOffset.UtcNow);
    }

    internal static WeatherReading Parse(string json, DateTimeOffset fetchedAt)
    {
        using var document = JsonDocument.Parse(json);
        var current = document.RootElement.GetProperty("current");
        var reading = new WeatherReading
        {
            Provider = "weatherapi",
            FetchedAt = fetchedAt,
            TemperatureC = current.GetProperty("temp_c").GetDouble(),
            Condition = current.GetProperty("condition").GetProperty("text").GetString() ?? ""
        };

        if (current.TryGetProperty("feelslike_c", out var feels) && feels.ValueKind == JsonValueKind.Number)
        {
            reading.FeelsLikeC = feels.GetDouble();
        }

        if (current.TryGetProperty("humidity", out var humidity) && humidity.ValueKind == JsonValueKind.Number)
        {
            reading.Humidity = humidity.GetInt32();
        }

        if (current.TryGetProperty("last_updated", out var updated) &&
            DateTime.TryParse(updated.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var observed))
        {
            reading.ObservationTime = new DateTimeOffset(observed);
        }
        else
        {
            reading.ObservationTime = fetchedAt;
        }

        return reading;
    }
}
