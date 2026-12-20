using Asl3Saytime.Config;
using Asl3Saytime.Speech;
using Asl3Saytime.Weather;

namespace Asl3Saytime.Playback;

internal sealed class Announcer
{
    private readonly SaytimeConfig _config;
    private readonly WeatherService _weather;
    private readonly GsmClipLocator _clips;
    private readonly IAsteriskPlayer _player;
    private readonly TimeProvider _clock;

    public Announcer(
        SaytimeConfig config,
        WeatherService weather,
        GsmClipLocator clips,
        IAsteriskPlayer player,
        TimeProvider? clock = null)
    {
        _config = config;
        _weather = weather;
        _clips = clips;
        _player = player;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<int> AnnounceAsync(CancellationToken cancellationToken)
    {
        using var announcementLock = AnnouncementLock.Acquire(_config.RuntimeDir);
        var lookup = await _weather.GetForAnnouncementAsync(cancellationToken).ConfigureAwait(false);
        if (lookup.Failure is not null)
        {
            Console.Error.WriteLine($"saytime: weather lookup failed: {lookup.Failure}");
            if (lookup.UsedStaleCache)
            {
                Console.Error.WriteLine("saytime: announcing last good weather from cache.");
            }
            else
            {
                Console.Error.WriteLine("saytime: announcing time only.");
            }
        }

        var phrases = AnnouncementPhrases.Build(
            _clock.GetLocalNow().DateTime,
            _config,
            lookup.Reading,
            _clips.Exists);

        var files = _clips.Resolve(phrases, missing => Console.Error.WriteLine($"saytime: missing clip '{missing}', skipping."));
        if (files.Count == 0)
        {
            Console.Error.WriteLine("saytime: no playable clips remain.");
            return 1;
        }

        var output = Path.Combine(_config.RuntimeDir, $"announce-{Environment.ProcessId}.gsm");
        GsmConcatenator.Concatenate(files, output);

        try
        {
            var playbackPath = Path.Combine(_config.RuntimeDir, $"announce-{Environment.ProcessId}");
            await _player.PlayLocalAsync(_config.Node, playbackPath.Replace('\\', '/'), cancellationToken).ConfigureAwait(false);
            var duration = GsmConcatenator.EstimateDuration(new FileInfo(output).Length);
            await Task.Delay(duration, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            TryDelete(output);
        }

        return 0;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Leave a leftover unique file rather than failing the announcement.
        }
    }
}
