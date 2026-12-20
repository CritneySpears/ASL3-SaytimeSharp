using Asl3Saytime.Config;
using Asl3Saytime.Weather;

namespace Asl3Saytime.Tests;

public class WeatherCacheTests
{
    [Fact]
    public void Fresh_cache_does_not_need_a_refresh()
    {
        var cached = Reading(DateTimeOffset.Parse("2026-12-20T14:00:00Z"));
        var decision = WeatherCache.Decide(cached, DateTimeOffset.Parse("2026-12-20T14:10:00Z"), 20, 90);
        Assert.Equal(CacheDecision.Fresh, decision);
    }

    [Fact]
    public void Stale_cache_is_usable_inside_the_hard_maximum()
    {
        var cached = Reading(DateTimeOffset.Parse("2026-12-20T13:00:00Z"));
        var decision = WeatherCache.Decide(cached, DateTimeOffset.Parse("2026-12-20T14:00:00Z"), 20, 90);
        Assert.Equal(CacheDecision.StaleUsable, decision);
    }

    [Fact]
    public void Expired_cache_is_not_usable()
    {
        var cached = Reading(DateTimeOffset.Parse("2026-12-20T12:00:00Z"));
        var decision = WeatherCache.Decide(cached, DateTimeOffset.Parse("2026-12-20T14:00:00Z"), 20, 90);
        Assert.Equal(CacheDecision.Expired, decision);
    }

    [Fact]
    public async Task Announcement_uses_fresh_cache_without_refreshing()
    {
        var runtime = CreateRuntimeDir();
        try
        {
            var cache = new WeatherCache(runtime);
            cache.Write(Reading(DateTimeOffset.UtcNow.AddMinutes(-5)));
            var service = CreateService(runtime, cache, new FailingProvider());

            var result = await service.GetForAnnouncementAsync(CancellationToken.None);
            Assert.True(result.AnnounceWeather);
            Assert.False(result.UsedStaleCache);
            Assert.Equal("cloudy", result.Reading!.Condition);
        }
        finally
        {
            Directory.Delete(runtime, recursive: true);
        }
    }

    [Fact]
    public async Task Announcement_uses_stale_cache_when_refresh_fails()
    {
        var runtime = CreateRuntimeDir();
        try
        {
            var cache = new WeatherCache(runtime);
            cache.Write(Reading(DateTimeOffset.UtcNow.AddMinutes(-40)));
            var service = CreateService(runtime, cache, new FailingProvider());

            var result = await service.GetForAnnouncementAsync(CancellationToken.None);
            Assert.True(result.AnnounceWeather);
            Assert.True(result.UsedStaleCache);
            Assert.Equal("cloudy", result.Reading!.Condition);
        }
        finally
        {
            Directory.Delete(runtime, recursive: true);
        }
    }

    [Fact]
    public async Task Announcement_falls_back_to_time_only_when_cache_is_too_old()
    {
        var runtime = CreateRuntimeDir();
        try
        {
            var cache = new WeatherCache(runtime);
            cache.Write(Reading(DateTimeOffset.UtcNow.AddHours(-3)));
            var service = CreateService(runtime, cache, new FailingProvider());

            var result = await service.GetForAnnouncementAsync(CancellationToken.None);
            Assert.False(result.AnnounceWeather);
            Assert.NotNull(result.Failure);
        }
        finally
        {
            Directory.Delete(runtime, recursive: true);
        }
    }

    private static WeatherService CreateService(string runtime, WeatherCache cache, IWeatherProvider provider)
    {
        var config = new SaytimeConfig
        {
            Node = "58176",
            Location = "51.5074,-0.1278",
            RuntimeDir = runtime,
            CacheMaxAgeMinutes = 20,
            CacheHardMaxAgeMinutes = 90
        };
        return new WeatherService(config, provider, new LocationResolver(new UnusedHttpFetcher()), cache);
    }

    private static WeatherReading Reading(DateTimeOffset fetchedAt) => new()
    {
        Condition = "cloudy",
        TemperatureC = 8,
        FetchedAt = fetchedAt,
        ObservationTime = fetchedAt,
        Provider = "openmeteo"
    };

    private static string CreateRuntimeDir()
    {
        var path = Path.Combine(Path.GetTempPath(), $"saytime-cache-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class FailingProvider : IWeatherProvider
    {
        public string Name => "failing";

        public Task<WeatherReading> GetCurrentAsync(SaytimeConfig config, GeoPoint location, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("provider unavailable");
    }

    private sealed class UnusedHttpFetcher : IHttpFetcher
    {
        public Task<HttpFetchResult> GetAsync(Uri uri, IReadOnlyDictionary<string, string>? headers, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("HTTP should not be used for coordinate locations.");
    }
}
