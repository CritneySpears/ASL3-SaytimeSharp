namespace Asl3Saytime.Playback;

internal static class GsmConcatenator
{
    public const int BytesPerSecond = 1650;

    public static void Concatenate(IReadOnlyList<string> clipPaths, string outputPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        using var output = File.Create(outputPath);
        foreach (var clip in clipPaths)
        {
            using var input = File.OpenRead(clip);
            input.CopyTo(output);
        }
    }

    public static TimeSpan EstimateDuration(long byteLength)
    {
        var seconds = byteLength <= 0 ? 0 : byteLength / (double)BytesPerSecond;
        return TimeSpan.FromSeconds(seconds) + TimeSpan.FromMilliseconds(750);
    }
}
