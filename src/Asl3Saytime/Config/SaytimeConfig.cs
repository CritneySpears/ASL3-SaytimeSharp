namespace Asl3Saytime.Config;

internal sealed class SaytimeConfig
{
    public string Node { get; set; } = "";
    public string Location { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public string WeatherProvider { get; set; } = "openmeteo";
    public string WeatherApiKey { get; set; } = "";
    public string TimeFormat { get; set; } = "12";
    public string TempUnit { get; set; } = "C";
    public bool AnnounceFeelsLike { get; set; }
    public bool AnnounceHumidity { get; set; }
    public string SoundsDir { get; set; } = AppPaths.DefaultSoundsDir;
    public int CacheMaxAgeMinutes { get; set; } = 20;
    public int CacheHardMaxAgeMinutes { get; set; } = 90;
    public string RuntimeDir { get; set; } = AppPaths.DefaultRuntimeDir;

    public bool Use24HourTime => string.Equals(TimeFormat, "24", StringComparison.Ordinal);
    public bool UseFahrenheit => string.Equals(TempUnit, "F", StringComparison.OrdinalIgnoreCase);
    public string NormalizedProvider => WeatherProvider.Trim().ToLowerInvariant();

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(Node) || Node.Any(ch => !char.IsDigit(ch)))
        {
            errors.Add("Node must be a numeric AllStarLink node number.");
        }

        if (string.IsNullOrWhiteSpace(Location))
        {
            errors.Add("Location is required.");
        }

        if (!string.IsNullOrWhiteSpace(CountryCode) &&
            (CountryCode.Length != 2 || CountryCode.Any(ch => !char.IsLetter(ch))))
        {
            errors.Add("CountryCode must be a two-letter ISO country code when set.");
        }

        if (NormalizedProvider is not ("openmeteo" or "metno" or "weatherapi"))
        {
            errors.Add("WeatherProvider must be openmeteo, metno, or weatherapi.");
        }

        if (NormalizedProvider == "weatherapi" && string.IsNullOrWhiteSpace(WeatherApiKey))
        {
            errors.Add("WeatherApiKey is required when WeatherProvider is weatherapi.");
        }

        if (TimeFormat is not ("12" or "24"))
        {
            errors.Add("TimeFormat must be 12 or 24.");
        }

        if (!string.Equals(TempUnit, "C", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(TempUnit, "F", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("TempUnit must be C or F.");
        }

        if (string.IsNullOrWhiteSpace(SoundsDir))
        {
            errors.Add("SoundsDir is required.");
        }

        if (string.IsNullOrWhiteSpace(RuntimeDir))
        {
            errors.Add("RuntimeDir is required.");
        }

        if (CacheMaxAgeMinutes <= 0)
        {
            errors.Add("CacheMaxAgeMinutes must be greater than zero.");
        }

        if (CacheHardMaxAgeMinutes < CacheMaxAgeMinutes)
        {
            errors.Add("CacheHardMaxAgeMinutes must be at least CacheMaxAgeMinutes.");
        }

        return errors;
    }
}
