using System.Text.RegularExpressions;

namespace Asl3Saytime.Speech;

internal static partial class ConditionPhrases
{
    private static readonly HashSet<string> SkipWords = new(StringComparer.Ordinal)
    {
        "with", "in", "the", "and", "nearby"
    };

    public static IReadOnlyList<string> Build(string? condition, Func<string, bool> clipExists)
    {
        var phrase = Normalize(condition);
        if (phrase.Length == 0)
        {
            return [];
        }

        var hyphen = phrase.Replace(' ', '-');
        var underscore = phrase.Replace(' ', '_');
        if (clipExists(hyphen))
        {
            return [hyphen];
        }

        if (clipExists(underscore))
        {
            return [underscore];
        }

        var clips = new List<string>();
        foreach (var word in phrase.Replace('-', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (SkipWords.Contains(word))
            {
                continue;
            }

            clips.Add(word);
        }

        return clips;
    }

    private static string Normalize(string? condition)
    {
        if (string.IsNullOrWhiteSpace(condition))
        {
            return "";
        }

        var lowered = condition.Trim().ToLowerInvariant();
        lowered = NonSpeechChars().Replace(lowered, " ");
        return MultiSpace().Replace(lowered, " ").Trim();
    }

    [GeneratedRegex("[^a-z0-9\\s-]")]
    private static partial Regex NonSpeechChars();

    [GeneratedRegex("\\s+")]
    private static partial Regex MultiSpace();
}
