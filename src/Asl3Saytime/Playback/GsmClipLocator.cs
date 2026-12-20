namespace Asl3Saytime.Playback;

internal sealed class GsmClipLocator
{
    private readonly string _soundsDir;

    public GsmClipLocator(string soundsDir)
    {
        _soundsDir = soundsDir;
    }

    public bool Exists(string name) => Find(name) is not null;

    public string? Find(string name)
    {
        var sanitized = Sanitize(name);
        if (sanitized.Length == 0)
        {
            return null;
        }

        foreach (var candidate in Candidates(sanitized))
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    public IReadOnlyList<string> Resolve(IEnumerable<string> names, Action<string>? onMissing = null)
    {
        var files = new List<string>();
        foreach (var name in names)
        {
            var path = Find(name);
            if (path is null)
            {
                onMissing?.Invoke(name);
                continue;
            }

            files.Add(path);
        }

        return files;
    }

    private IEnumerable<string> Candidates(string name)
    {
        yield return Path.Combine(_soundsDir, $"{name}.gsm");
        yield return Path.Combine(_soundsDir, "digits", $"{name}.gsm");
        yield return Path.Combine(_soundsDir, "wx", $"{name}.gsm");
        yield return Path.Combine(_soundsDir, "weather", $"{name}.gsm");
        yield return Path.Combine(_soundsDir, "silence", $"{name}.gsm");
    }

    internal static string Sanitize(string name)
    {
        var lowered = name.Trim().ToLowerInvariant().Replace(' ', '-');
        return new string(lowered.Where(ch => char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-').ToArray());
    }
}
