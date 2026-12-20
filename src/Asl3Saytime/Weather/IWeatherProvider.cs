using Asl3Saytime.Config;

namespace Asl3Saytime.Weather;

internal interface IWeatherProvider
{
    string Name { get; }
    Task<WeatherReading> GetCurrentAsync(SaytimeConfig config, GeoPoint location, CancellationToken cancellationToken);
}
