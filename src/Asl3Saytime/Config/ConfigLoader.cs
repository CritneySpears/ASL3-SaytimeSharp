using System.Text.Json;

namespace Asl3Saytime.Config;

internal static class ConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true
    };

    public static string ResolvePath(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return Path.GetFullPath(explicitPath);
        }

        var fromEnvironment = Environment.GetEnvironmentVariable(AppPaths.ConfigEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return Path.GetFullPath(fromEnvironment);
        }

        return AppPaths.DefaultConfigFile;
    }

    public static SaytimeConfig Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Config file not found: {path}", path);
        }

        var json = File.ReadAllText(path);
        var config = JsonSerializer.Deserialize<SaytimeConfig>(json, JsonOptions)
            ?? throw new InvalidOperationException($"Config file is empty: {path}");

        config.Node = config.Node.Trim();
        config.Location = config.Location.Trim();
        config.CountryCode = config.CountryCode.Trim().ToUpperInvariant();
        config.WeatherProvider = config.WeatherProvider.Trim();
        config.TimeFormat = config.TimeFormat.Trim();
        config.TempUnit = config.TempUnit.Trim().ToUpperInvariant();
        config.SoundsDir = string.IsNullOrWhiteSpace(config.SoundsDir) ? AppPaths.DefaultSoundsDir : config.SoundsDir.Trim();
        config.RuntimeDir = string.IsNullOrWhiteSpace(config.RuntimeDir) ? AppPaths.DefaultRuntimeDir : config.RuntimeDir.Trim();
        return config;
    }

    public static string ToJson(SaytimeConfig config) => JsonSerializer.Serialize(config, JsonOptions);
}
