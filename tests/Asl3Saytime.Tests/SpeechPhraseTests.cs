using Asl3Saytime.Config;
using Asl3Saytime.Speech;
using Asl3Saytime.Weather;

namespace Asl3Saytime.Tests;

public class SpeechPhraseTests
{
    [Theory]
    [InlineData(0, 0, new[] { "good-morning", "the-time-is", "12", "a-m" })]
    [InlineData(12, 0, new[] { "good-afternoon", "the-time-is", "12", "p-m" })]
    [InlineData(9, 5, new[] { "good-morning", "the-time-is", "9", "oh", "5", "a-m" })]
    [InlineData(15, 21, new[] { "good-afternoon", "the-time-is", "3", "20", "1", "p-m" })]
    public void Builds_12_hour_time_phrases(int hour, int minute, string[] expected)
    {
        var actual = TimePhrases.Build(new DateTime(2026, 12, 20, hour, minute, 0), use24Hour: false);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0, 0, new[] { "good-morning", "the-time-is", "0", "0", "hundred", "hours" })]
    [InlineData(1, 0, new[] { "good-morning", "the-time-is", "0", "1", "hundred", "hours" })]
    [InlineData(9, 0, new[] { "good-morning", "the-time-is", "0", "9", "hundred", "hours" })]
    [InlineData(21, 0, new[] { "good-evening", "the-time-is", "20", "1", "hundred", "hours" })]
    [InlineData(1, 15, new[] { "good-morning", "the-time-is", "0", "1", "hour", "and", "15", "minutes" })]
    [InlineData(13, 1, new[] { "good-afternoon", "the-time-is", "13", "hours", "and", "1", "minute" })]
    public void Builds_24_hour_time_phrases(int hour, int minute, string[] expected)
    {
        var actual = TimePhrases.Build(new DateTime(2026, 12, 20, hour, minute, 0), use24Hour: true);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(7, new[] { "7" })]
    [InlineData(15, new[] { "15" })]
    [InlineData(20, new[] { "20" })]
    [InlineData(21, new[] { "20", "1" })]
    [InlineData(100, new[] { "1", "hundred" })]
    [InlineData(105, new[] { "1", "hundred", "5" })]
    [InlineData(-3, new[] { "minus", "3" })]
    [InlineData(215, new[] { "2", "1", "5" })]
    public void Builds_number_and_negative_temperature_phrases(int number, string[] expected)
    {
        Assert.Equal(expected, NumberPhrases.Build(number));
    }

    [Fact]
    public void Speaks_celsius_when_the_unit_clip_exists()
    {
        var reading = new WeatherReading
        {
            Condition = "Partly cloudy",
            TemperatureC = 8.9,
            FeelsLikeC = 4.2,
            Humidity = 87
        };
        var config = new SaytimeConfig
        {
            TempUnit = "C",
            AnnounceFeelsLike = true,
            AnnounceHumidity = true
        };

        var clips = WeatherPhrases.Build(reading, config, name => name is "celsius" or "partly-cloudy");
        Assert.Equal(
            ["weather", "conditions", "partly-cloudy", "temperature", "8", "celsius", "feels", "like", "4", "celsius", "humidity", "80", "7", "percent"],
            clips);
    }

    [Fact]
    public void Falls_back_to_degrees_and_condition_words()
    {
        var reading = new WeatherReading
        {
            Condition = "Light rain nearby",
            TemperatureC = -1.8
        };
        var config = new SaytimeConfig { TempUnit = "C" };

        var clips = WeatherPhrases.Build(reading, config, _ => false);
        Assert.Equal(
            ["weather", "conditions", "light", "rain", "temperature", "minus", "1", "degrees"],
            clips);
    }
}
