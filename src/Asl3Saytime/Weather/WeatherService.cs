using Asl3Saytime.Config;

namespace Asl3Saytime.Weather;

internal sealed class WeatherService
{
    private readonly SaytimeConfig _config;
    private readonly IWeatherProvider _provider;
    private readonly LocationResolver _locations;
    private readonly WeatherCache _cache;
    private readonly TimeProvider _clock;

    public WeatherService(
        SaytimeConfig config,
        IWeatherProvider provider,
        LocationResolver locations,
        WeatherCache cache,
        TimeProvider? clock = null)
    {
        _config = config;
        _provider = provider;
        _locations = locations;
        _cache = cache;
        _clock = clock ?? TimeProvider.System;
    }

    public WeatherCache Cache => _cache;

    public async Task<WeatherReading> RefreshAsync(CancellationToken cancellationToken)
    {
        var location = await _locations.ResolveAsync(_config, cancellationToken).ConfigureAwait(false);
        var reading = await _provider.GetCurrentAsync(_config, location, cancellationToken).ConfigureAwait(false);
        reading.FetchedAt = _clock.GetUtcNow();
        _cache.Write(reading);
        return reading;
    }

    public async Task<WeatherLookupResult> GetForAnnouncementAsync(CancellationToken cancellationToken)
    {
        var now = _clock.GetUtcNow();
        var cached = _cache.TryRead();
        var decision = WeatherCache.Decide(cached, now, _config.CacheMaxAgeMinutes, _config.CacheHardMaxAgeMinutes);
        if (decision == CacheDecision.Fresh && cached is not null)
        {
            return WeatherLookupResult.FromCache(cached, stale: false);
        }

        try
        {
            var refreshed = await RefreshAsync(cancellationToken).ConfigureAwait(false);
            return WeatherLookupResult.FromCache(refreshed, stale: false);
        }
        catch (Exception ex)
        {
            if (cached is not null &&
                WeatherCache.Decide(cached, now, _config.CacheMaxAgeMinutes, _config.CacheHardMaxAgeMinutes) == CacheDecision.StaleUsable)
            {
                return WeatherLookupResult.FromCache(cached, stale: true, ex.Message);
            }

            return WeatherLookupResult.TimeOnly(ex.Message);
        }
    }
}

internal sealed class WeatherLookupResult
{
    public WeatherReading? Reading { get; init; }
    public bool UsedStaleCache { get; init; }
    public string? Failure { get; init; }
    public bool AnnounceWeather => Reading is not null;

    public static WeatherLookupResult FromCache(WeatherReading reading, bool stale, string? failure = null) => new()
    {
        Reading = reading,
        UsedStaleCache = stale,
        Failure = failure
    };

    public static WeatherLookupResult TimeOnly(string failure) => new()
    {
        Failure = failure
    };
}
