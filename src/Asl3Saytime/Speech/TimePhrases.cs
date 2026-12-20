namespace Asl3Saytime.Speech;

internal static class TimePhrases
{
    public static IReadOnlyList<string> Build(DateTime localTime, bool use24Hour)
    {
        var clips = new List<string>();
        var hour = localTime.Hour;
        var minute = localTime.Minute;

        if (hour < 12)
        {
            clips.Add("good-morning");
        }
        else if (hour < 18)
        {
            clips.Add("good-afternoon");
        }
        else
        {
            clips.Add("good-evening");
        }

        clips.Add("the-time-is");

        if (use24Hour)
        {
            if (hour < 10)
            {
                clips.Add("0");
            }

            clips.AddRange(NumberPhrases.Build(hour));
            if (minute == 0)
            {
                clips.Add("hundred");
                clips.Add("hours");
            }
            else
            {
                clips.Add(hour == 1 ? "hour" : "hours");
                clips.Add("and");
                clips.AddRange(NumberPhrases.Build(minute));
                clips.Add(minute == 1 ? "minute" : "minutes");
            }
        }
        else
        {
            var hour12 = hour % 12;
            if (hour12 == 0)
            {
                hour12 = 12;
            }

            clips.AddRange(NumberPhrases.Build(hour12));
            if (minute is > 0 and < 10)
            {
                clips.Add("oh");
                clips.AddRange(NumberPhrases.Build(minute));
            }
            else if (minute >= 10)
            {
                clips.AddRange(NumberPhrases.Build(minute));
            }

            clips.Add(hour >= 12 ? "p-m" : "a-m");
        }

        return clips;
    }
}
