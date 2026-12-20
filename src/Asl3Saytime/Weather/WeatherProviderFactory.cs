using Asl3Saytime.Config;

namespace Asl3Saytime.Weather;

internal static class WeatherProviderFactory
{
    public static IWeatherProvider Create(SaytimeConfig config, IHttpFetcher http)
    {
        return config.NormalizedProvider switch
        {
            "openmeteo" => new OpenMeteoProvider(http),
            "metno" => new MetNorwayProvider(http, config.RuntimeDir),
            "weatherapi" => new WeatherApiProvider(http),
            _ => throw new InvalidOperationException($"Unknown weather provider '{config.WeatherProvider}'.")
        };
    }
}
