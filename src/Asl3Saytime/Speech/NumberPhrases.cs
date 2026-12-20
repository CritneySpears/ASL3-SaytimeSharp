namespace Asl3Saytime.Speech;

internal static class NumberPhrases
{
    public static IReadOnlyList<string> Build(int number)
    {
        var clips = new List<string>();
        if (number < 0)
        {
            clips.Add("minus");
            number = Math.Abs(number);
        }

        clips.AddRange(BuildNonNegative(number));
        return clips;
    }

    private static IEnumerable<string> BuildNonNegative(int number)
    {
        if (number < 20)
        {
            yield return number.ToString();
            yield break;
        }

        if (number < 100)
        {
            var tens = number / 10 * 10;
            var ones = number % 10;
            yield return tens.ToString();
            if (ones != 0)
            {
                yield return ones.ToString();
            }

            yield break;
        }

        if (number < 200)
        {
            yield return "1";
            yield return "hundred";
            var rest = number - 100;
            if (rest != 0)
            {
                foreach (var clip in BuildNonNegative(rest))
                {
                    yield return clip;
                }
            }

            yield break;
        }

        foreach (var digit in number.ToString())
        {
            yield return digit.ToString();
        }
    }
}
