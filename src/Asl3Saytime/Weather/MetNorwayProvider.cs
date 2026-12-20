using System.Globalization;
using System.Text.Json;
using Asl3Saytime.Config;

namespace Asl3Saytime.Weather;

internal sealed class MetNorwayProvider : IWeatherProvider
{
    private readonly IHttpFetcher _http;
    private readonly string _runtimeDir;

    public MetNorwayProvider(IHttpFetcher http, string runtimeDir)
    {
        _http = http;
        _runtimeDir = runtimeDir;
    }

    public string Name => "metno";

    public async Task<WeatherReading> GetCurrentAsync(SaytimeConfig config, GeoPoint location, CancellationToken cancellationToken)
    {
        var point = location.Rounded();
        var cache = MetHttpCache.Load(_runtimeDir);
        var now = DateTimeOffset.UtcNow;

        if (cache is not null &&
            cache.Expires is not null &&
            cache.Expires > now &&
            cache.Latitude == point.Latitude &&
            cache.Longitude == point.Longitude &&
            !string.IsNullOrWhiteSpace(cache.Body))
        {
            return Parse(cache.Body, now);
        }

        var uri = new Uri(
            "https://api.met.no/weatherapi/locationforecast/2.0/compact" +
            $"?lat={point.Latitude.ToString("0.####", CultureInfo.InvariantCulture)}" +
            $"&lon={point.Longitude.ToString("0.####", CultureInfo.InvariantCulture)}");

        Dictionary<string, string>? headers = null;
        if (!string.IsNullOrWhiteSpace(cache?.LastModified) &&
            cache.Latitude == point.Latitude &&
            cache.Longitude == point.Longitude)
        {
            headers = new Dictionary<string, string>
            {
                ["If-Modified-Since"] = cache.LastModified
            };
        }

        var response = await _http.GetAsync(uri, headers, cancellationToken).ConfigureAwait(false);
        if (response.NotModified && cache is not null && !string.IsNullOrWhiteSpace(cache.Body))
        {
            cache.Expires = response.Expires ?? now.AddMinutes(30);
            cache.LastModified = response.LastModified ?? cache.LastModified;
            cache.Save(_runtimeDir);
            return Parse(cache.Body, now);
        }

        if (!response.Success)
        {
            throw new InvalidOperationException($"MET Norway request failed with HTTP {response.StatusCode}.");
        }

        var stored = new MetHttpCache
        {
            Latitude = point.Latitude,
            Longitude = point.Longitude,
            Body = response.Body,
            LastModified = response.LastModified,
            Expires = response.Expires ?? now.AddMinutes(30)
        };
        stored.Save(_runtimeDir);
        return Parse(response.Body, now);
    }

    internal static WeatherReading Parse(string json, DateTimeOffset fetchedAt)
    {
        using var document = JsonDocument.Parse(json);
        var series = document.RootElement.GetProperty("properties").GetProperty("timeseries");
        if (series.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("MET Norway response did not include a timeseries.");
        }

        var first = series[0];
        var instant = first.GetProperty("data").GetProperty("instant").GetProperty("details");
        var reading = new WeatherReading
        {
            Provider = "metno",
            FetchedAt = fetchedAt,
            TemperatureC = instant.GetProperty("air_temperature").GetDouble()
        };

        if (instant.TryGetProperty("relative_humidity", out var humidity) && humidity.ValueKind == JsonValueKind.Number)
        {
            reading.Humidity = (int)Math.Round(humidity.GetDouble());
        }

        double? cloudCover = null;
        if (instant.TryGetProperty("cloud_area_fraction", out var cloud) && cloud.ValueKind == JsonValueKind.Number)
        {
            cloudCover = cloud.GetDouble();
        }

        string? symbol = null;
        if (first.GetProperty("data").TryGetProperty("next_1_hours", out var nextHour) &&
            nextHour.TryGetProperty("summary", out var summary) &&
            summary.TryGetProperty("symbol_code", out var symbolCode))
        {
            symbol = symbolCode.GetString();
        }

        reading.Condition = ConditionMaps.FromMetSymbol(symbol, cloudCover);

        if (first.TryGetProperty("time", out var time) &&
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

    private sealed class MetHttpCache
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string Body { get; set; } = "";
        public string? LastModified { get; set; }
        public DateTimeOffset? Expires { get; set; }

        public static MetHttpCache? Load(string runtimeDir)
        {
            var path = Path.Combine(runtimeDir, "metno-http.json");
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<MetHttpCache>(File.ReadAllText(path));
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public void Save(string runtimeDir)
        {
            Directory.CreateDirectory(runtimeDir);
            var path = Path.Combine(runtimeDir, "metno-http.json");
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this));
            File.Move(temp, path, overwrite: true);
        }
    }
}
