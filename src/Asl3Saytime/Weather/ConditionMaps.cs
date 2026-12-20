namespace Asl3Saytime.Weather;

internal static class ConditionMaps
{
    public static string FromWmo(int code) => code switch
    {
        0 => "clear",
        1 => "mostly clear",
        2 => "partly cloudy",
        3 => "cloudy",
        45 or 48 => "fog",
        51 or 53 or 55 => "drizzle",
        56 or 57 => "freezing drizzle",
        61 => "light rain",
        63 => "rain",
        65 => "heavy rain",
        66 or 67 => "freezing rain",
        71 => "light snow",
        73 => "snow",
        75 => "heavy snow",
        77 => "snow",
        80 => "light rain",
        81 => "rain",
        82 => "heavy rain",
        85 => "light snow",
        86 => "heavy snow",
        95 => "thunderstorm",
        96 or 99 => "thunderstorm",
        _ => "cloudy"
    };

    public static string FromMetSymbol(string? symbolCode, double? cloudCover)
    {
        if (!string.IsNullOrWhiteSpace(symbolCode))
        {
            var symbol = symbolCode.Trim().ToLowerInvariant();
            symbol = symbol.Replace("_day", "", StringComparison.Ordinal)
                .Replace("_night", "", StringComparison.Ordinal)
                .Replace("_polartwilight", "", StringComparison.Ordinal);

            return symbol switch
            {
                "clearsky" => "clear",
                "fair" => "fair",
                "partlycloudy" => "partly cloudy",
                "cloudy" => "cloudy",
                "fog" => "fog",
                "lightrain" => "light rain",
                "rain" => "rain",
                "heavyrain" => "heavy rain",
                "lightrainshowers" => "light rain",
                "rainshowers" => "rain",
                "heavyrainshowers" => "heavy rain",
                "lightsleet" or "sleet" or "heavysleet" => "sleet",
                "lightsnow" => "light snow",
                "snow" => "snow",
                "heavysnow" => "heavy snow",
                "lightsnowshowers" => "light snow",
                "snowshowers" => "snow",
                "heavysnowshowers" => "heavy snow",
                "thunderstorm" or "lightrainandthunder" or "rainandthunder" or "heavyrainandthunder" => "thunderstorm",
                _ when symbol.Contains("thunder", StringComparison.Ordinal) => "thunderstorm",
                _ when symbol.Contains("snow", StringComparison.Ordinal) => "snow",
                _ when symbol.Contains("rain", StringComparison.Ordinal) => "rain",
                _ when symbol.Contains("fog", StringComparison.Ordinal) => "fog",
                _ => FromCloudCover(cloudCover)
            };
        }

        return FromCloudCover(cloudCover);
    }

    public static string FromCloudCover(double? cloudCover) => cloudCover switch
    {
        null => "cloudy",
        < 13 => "clear",
        < 38 => "fair",
        < 63 => "partly cloudy",
        < 88 => "cloudy",
        _ => "cloudy"
    };
}
