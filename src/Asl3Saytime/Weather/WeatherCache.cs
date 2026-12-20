using System.Text.Json;

namespace Asl3Saytime.Weather;

internal sealed class WeatherCache
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _path;

    public WeatherCache(string runtimeDir)
    {
        Directory.CreateDirectory(runtimeDir);
        _path = Path.Combine(runtimeDir, "weather.json");
    }

    public string PathOnDisk => _path;

    public WeatherReading? TryRead()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<WeatherReading>(File.ReadAllText(_path), JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            return null;
        }
    }

    public void Write(WeatherReading reading)
    {
        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(reading, JsonOptions));
        File.Move(temp, _path, overwrite: true);
    }

    public static CacheDecision Decide(WeatherReading? cached, DateTimeOffset now, int maxAgeMinutes, int hardMaxAgeMinutes)
    {
        if (cached is null)
        {
            return CacheDecision.RefreshRequired;
        }

        var age = now - cached.FetchedAt;
        if (age <= TimeSpan.FromMinutes(maxAgeMinutes))
        {
            return CacheDecision.Fresh;
        }

        if (age <= TimeSpan.FromMinutes(hardMaxAgeMinutes))
        {
            return CacheDecision.StaleUsable;
        }

        return CacheDecision.Expired;
    }
}

internal enum CacheDecision
{
    Fresh,
    RefreshRequired,
    StaleUsable,
    Expired
}
