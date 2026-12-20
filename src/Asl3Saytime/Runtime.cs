using Asl3Saytime.Config;
using Asl3Saytime.Playback;
using Asl3Saytime.Weather;

namespace Asl3Saytime;

internal sealed class Runtime : IDisposable
{
    public Runtime(SaytimeConfig config)
    {
        Config = config;
        Http = new HttpFetcher();
        Locations = new LocationResolver(Http);
        Provider = WeatherProviderFactory.Create(config, Http);
        Cache = new WeatherCache(config.RuntimeDir);
        Weather = new WeatherService(config, Provider, Locations, Cache);
        Clips = new GsmClipLocator(config.SoundsDir);
        Player = new AsteriskPlayer();
        Announcer = new Announcer(config, Weather, Clips, Player);
    }

    public SaytimeConfig Config { get; }
    public HttpFetcher Http { get; }
    public LocationResolver Locations { get; }
    public IWeatherProvider Provider { get; }
    public WeatherCache Cache { get; }
    public WeatherService Weather { get; }
    public GsmClipLocator Clips { get; }
    public IAsteriskPlayer Player { get; }
    public Announcer Announcer { get; }

    public void Dispose() => Http.Dispose();
}
