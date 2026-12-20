using Asl3Saytime.Config;
using Asl3Saytime.Weather;

namespace Asl3Saytime.Speech;

internal static class AnnouncementPhrases
{
    public static IReadOnlyList<string> Build(
        DateTime localTime,
        SaytimeConfig config,
        WeatherReading? weather,
        Func<string, bool> clipExists)
    {
        var clips = new List<string>();
        clips.AddRange(TimePhrases.Build(localTime, config.Use24HourTime));

        if (weather is not null)
        {
            if (clipExists("pause-350ms"))
            {
                clips.Add("pause-350ms");
            }

            clips.AddRange(WeatherPhrases.Build(weather, config, clipExists));
        }

        return clips;
    }
}
