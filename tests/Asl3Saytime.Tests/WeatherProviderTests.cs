using Asl3Saytime.Weather;

namespace Asl3Saytime.Tests;

public class WeatherProviderTests
{
    [Fact]
    public void Parses_open_meteo_current_conditions()
    {
        var reading = OpenMeteoProvider.Parse(ReadFixture("openmeteo-current.json"), DateTimeOffset.Parse("2026-12-20T14:05:00Z"));
        Assert.Equal("openmeteo", reading.Provider);
        Assert.Equal("drizzle", reading.Condition);
        Assert.Equal(7.9, reading.TemperatureC);
        Assert.Equal(4.6, reading.FeelsLikeC);
        Assert.Equal(87, reading.Humidity);
    }

    [Fact]
    public void Parses_met_norway_symbol_code()
    {
        var reading = MetNorwayProvider.Parse(ReadFixture("metno-compact.json"), DateTimeOffset.Parse("2026-12-20T14:05:00Z"));
        Assert.Equal("cloudy", reading.Condition);
        Assert.Equal(7.3, reading.TemperatureC);
        Assert.Equal(88, reading.Humidity);
        Assert.Null(reading.FeelsLikeC);
    }

    [Fact]
    public void Falls_back_to_met_norway_cloud_cover()
    {
        var reading = MetNorwayProvider.Parse(ReadFixture("metno-cloud-fallback.json"), DateTimeOffset.UtcNow);
        Assert.Equal("clear", reading.Condition);
        Assert.Equal(3.2, reading.TemperatureC);
    }

    [Fact]
    public void Parses_weatherapi_current_conditions()
    {
        var reading = WeatherApiProvider.Parse(ReadFixture("weatherapi-current.json"), DateTimeOffset.Parse("2026-12-20T14:05:00Z"));
        Assert.Equal("Partly cloudy", reading.Condition);
        Assert.Equal(8.4, reading.TemperatureC);
        Assert.Equal(5.1, reading.FeelsLikeC);
        Assert.Equal(82, reading.Humidity);
        Assert.Equal(47.12, reading.TemperatureF, 2);
    }

    [Fact]
    public void Rounds_coordinates_to_four_decimals()
    {
        Assert.True(GeoPoint.TryParse("51.5074123, -0.1278456", out var point));
        Assert.Equal("51.5074,-0.1278", point.ToQuery());
    }

    private static string ReadFixture(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
