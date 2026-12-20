namespace Asl3Saytime.Weather;

internal sealed class WeatherReading
{
    public string Condition { get; set; } = "";
    public double TemperatureC { get; set; }
    public double? FeelsLikeC { get; set; }
    public int? Humidity { get; set; }
    public DateTimeOffset ObservationTime { get; set; }
    public string Provider { get; set; } = "";
    public DateTimeOffset FetchedAt { get; set; }

    public double TemperatureF => CelsiusToFahrenheit(TemperatureC);
    public double? FeelsLikeF => FeelsLikeC is null ? null : CelsiusToFahrenheit(FeelsLikeC.Value);

    public static double CelsiusToFahrenheit(double celsius) => (celsius * 9.0 / 5.0) + 32.0;
}
