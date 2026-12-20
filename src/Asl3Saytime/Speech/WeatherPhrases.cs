using Asl3Saytime.Config;
using Asl3Saytime.Weather;

namespace Asl3Saytime.Speech;

internal static class WeatherPhrases
{
    public static IReadOnlyList<string> Build(WeatherReading reading, SaytimeConfig config, Func<string, bool> clipExists)
    {
        var clips = new List<string> { "weather", "conditions" };
        clips.AddRange(ConditionPhrases.Build(reading.Condition, clipExists));

        var temperature = ToSpokenTemperature(config.UseFahrenheit ? reading.TemperatureF : reading.TemperatureC);
        clips.Add("temperature");
        clips.AddRange(NumberPhrases.Build(temperature));
        clips.AddRange(UnitPhrases(config, clipExists));

        if (config.AnnounceFeelsLike && reading.FeelsLikeC is not null)
        {
            var feels = ToSpokenTemperature(config.UseFahrenheit ? reading.FeelsLikeF!.Value : reading.FeelsLikeC.Value);
            clips.Add("feels");
            clips.Add("like");
            clips.AddRange(NumberPhrases.Build(feels));
            clips.AddRange(UnitPhrases(config, clipExists));
        }

        if (config.AnnounceHumidity && reading.Humidity is not null)
        {
            clips.Add("humidity");
            clips.AddRange(NumberPhrases.Build(reading.Humidity.Value));
            clips.Add("percent");
        }

        return clips;
    }

    private static IEnumerable<string> UnitPhrases(SaytimeConfig config, Func<string, bool> clipExists)
    {
        var unitClip = config.UseFahrenheit ? "fahrenheit" : "celsius";
        if (clipExists(unitClip))
        {
            yield return unitClip;
        }
        else
        {
            yield return "degrees";
        }
    }

    internal static int ToSpokenTemperature(double value) => (int)value;
}
