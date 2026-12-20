using System.Globalization;
using System.Text.Json;
using Asl3Saytime.Config;

namespace Asl3Saytime.Weather;

internal sealed class OpenMeteoProvider : IWeatherProvider
{
    private readonly IHttpFetcher _http;

    public OpenMeteoProvider(IHttpFetcher http)
    {
        _http = http;
    }

    public string Name => "openmeteo";

    public async Task<WeatherReading> GetCurrentAsync(SaytimeConfig config, GeoPoint location, CancellationToken cancellationToken)
    {
        var point = location.Rounded();
        var uri = new Uri(
            "https://api.open-meteo.com/v1/forecast" +
            $"?latitude={point.Latitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&longitude={point.Longitude.ToString(CultureInfo.InvariantCulture)}" +
            "&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code");

        var response = await _http.GetAsync(uri, null, cancellationToken).ConfigureAwait(false);
        if (!response.Success)
        {
            throw new InvalidOperationException($"Open-Meteo request failed with HTTP {response.StatusCode}.");
        }

        return Parse(response.Body, DateTimeOffset.UtcNow);
    }

    internal static WeatherReading Parse(string json, DateTimeOffset fetchedAt)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("current", out var current))
        {
            throw new InvalidOperationException("Open-Meteo response did not include current conditions.");
        }

        var reading = new WeatherReading
        {
            Provider = "openmeteo",
            FetchedAt = fetchedAt,
            TemperatureC = current.GetProperty("temperature_2m").GetDouble(),
            Condition = ConditionMaps.FromWmo(current.GetProperty("weather_code").GetInt32())
        };

        if (current.TryGetProperty("apparent_temperature", out var feels) && feels.ValueKind == JsonValueKind.Number)
        {
            reading.FeelsLikeC = feels.GetDouble();
        }

        if (current.TryGetProperty("relative_humidity_2m", out var humidity) && humidity.ValueKind == JsonValueKind.Number)
        {
            reading.Humidity = (int)Math.Round(humidity.GetDouble());
        }

        if (current.TryGetProperty("time", out var time) &&
            DateTimeOffset.TryParse(time.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var observed))
        {
            reading.ObservationTime = observed;
        }
        else
        {
            reading.ObservationTime = fetchedAt;
        }

        return reading;
    }
}
