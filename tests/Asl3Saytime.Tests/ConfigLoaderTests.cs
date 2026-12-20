using Asl3Saytime.Config;

namespace Asl3Saytime.Tests;

public class ConfigLoaderTests
{
    [Fact]
    public void Loads_sample_shape_and_validates_a_complete_config()
    {
        var path = Path.Combine(Path.GetTempPath(), $"saytime-config-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, """
            {
              "Node": "58176",
              "Location": "London",
              "CountryCode": "gb",
              "WeatherProvider": "OpenMeteo",
              "TimeFormat": "24",
              "TempUnit": "c",
              "AnnounceFeelsLike": true,
              "AnnounceHumidity": false,
              "SoundsDir": "/usr/local/share/asterisk/sounds/custom",
              "CacheMaxAgeMinutes": 20
            }
            """);

        try
        {
            var config = ConfigLoader.Load(path);
            Assert.Equal("GB", config.CountryCode);
            Assert.Equal("openmeteo", config.NormalizedProvider);
            Assert.Equal("C", config.TempUnit);
            Assert.True(config.Use24HourTime);
            Assert.Empty(config.Validate());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Rejects_weatherapi_without_a_key()
    {
        var config = new SaytimeConfig
        {
            Node = "58176",
            Location = "London",
            WeatherProvider = "weatherapi"
        };

        Assert.Contains(config.Validate(), error => error.Contains("WeatherApiKey", StringComparison.Ordinal));
    }
}
