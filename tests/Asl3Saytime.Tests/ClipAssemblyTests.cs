using Asl3Saytime.Playback;

namespace Asl3Saytime.Tests;

public class ClipAssemblyTests
{
    [Fact]
    public void Concatenates_clips_in_phrase_order_and_skips_missing_files()
    {
        var root = Path.Combine(Path.GetTempPath(), $"saytime-clips-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(root, "digits"));
        Directory.CreateDirectory(Path.Combine(root, "wx"));

        try
        {
            File.WriteAllBytes(Path.Combine(root, "good-morning.gsm"), [1, 2, 3]);
            File.WriteAllBytes(Path.Combine(root, "digits", "12.gsm"), [4, 5]);
            File.WriteAllBytes(Path.Combine(root, "wx", "cloudy.gsm"), [6]);

            var locator = new GsmClipLocator(root);
            var missing = new List<string>();
            var files = locator.Resolve(["good-morning", "the-time-is", "12", "cloudy"], missing.Add);

            Assert.Equal(
                [
                    Path.Combine(root, "good-morning.gsm"),
                    Path.Combine(root, "digits", "12.gsm"),
                    Path.Combine(root, "wx", "cloudy.gsm")
                ],
                files);
            Assert.Equal(["the-time-is"], missing);

            var output = Path.Combine(root, "announce.gsm");
            GsmConcatenator.Concatenate(files, output);
            Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, File.ReadAllBytes(output));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Estimates_playback_duration_from_gsm_length()
    {
        var duration = GsmConcatenator.EstimateDuration(1650);
        Assert.Equal(TimeSpan.FromSeconds(1) + TimeSpan.FromMilliseconds(750), duration);
    }
}
