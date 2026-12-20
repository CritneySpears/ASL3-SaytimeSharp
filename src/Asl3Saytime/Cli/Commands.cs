using Asl3Saytime.Config;
using Asl3Saytime.Speech;
using Asl3Saytime.Weather;

namespace Asl3Saytime.Cli;

internal static class Commands
{
    public static Task<int> AnnounceAsync(string configPath)
    {
        var config = LoadValidated(configPath);
        Console.WriteLine($"announce is not wired yet. Loaded config for node {config.Node}.");
        return Task.FromResult(0);
    }

    public static async Task<int> RefreshAsync(string configPath)
    {
        var config = LoadValidated(configPath);
        using var http = new HttpFetcher();
        var cache = new WeatherCache(config.RuntimeDir);
        var service = new WeatherService(
            config,
            WeatherProviderFactory.Create(config, http),
            new LocationResolver(http),
            cache);
        var reading = await service.RefreshAsync(CancellationToken.None);
        Console.WriteLine($"Cached {reading.Provider} weather: {reading.Condition}, {reading.TemperatureC:0.0} C");
        return 0;
    }

    public static int Status(string configPath)
    {
        var config = ConfigLoader.Load(configPath);
        var errors = config.Validate();

        Console.WriteLine($"Config: {configPath}");
        Console.WriteLine($"Node: {config.Node}");
        Console.WriteLine($"Location: {config.Location}");
        Console.WriteLine($"CountryCode: {config.CountryCode}");
        Console.WriteLine($"WeatherProvider: {config.NormalizedProvider}");
        Console.WriteLine($"TimeFormat: {config.TimeFormat}");
        Console.WriteLine($"TempUnit: {config.TempUnit}");
        Console.WriteLine($"AnnounceFeelsLike: {config.AnnounceFeelsLike}");
        Console.WriteLine($"AnnounceHumidity: {config.AnnounceHumidity}");
        Console.WriteLine($"SoundsDir: {config.SoundsDir}");
        Console.WriteLine($"RuntimeDir: {config.RuntimeDir}");
        Console.WriteLine($"CacheMaxAgeMinutes: {config.CacheMaxAgeMinutes}");
        Console.WriteLine($"CacheHardMaxAgeMinutes: {config.CacheHardMaxAgeMinutes}");
        WeatherReading? cached = null;
        try
        {
            Directory.CreateDirectory(config.RuntimeDir);
            cached = new WeatherCache(config.RuntimeDir).TryRead();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Weather cache: {ex.Message}");
        }

        if (cached is null)
        {
            Console.WriteLine("Weather cache: empty");
        }
        else
        {
            var age = DateTimeOffset.UtcNow - cached.FetchedAt;
            Console.WriteLine($"Weather cache: {cached.Provider} {cached.Condition}, {cached.TemperatureC:0.0} C, age {age.TotalMinutes:0.0} min");
        }

        Console.WriteLine("Phrase list:");
        foreach (var phrase in AnnouncementPhrases.Build(DateTime.Now, config, cached, clipExists: _ => true))
        {
            Console.WriteLine($"  {phrase}");
        }

        if (errors.Count > 0)
        {
            Console.WriteLine("Config errors:");
            foreach (var error in errors)
            {
                Console.WriteLine($"  - {error}");
            }

            return 1;
        }

        return 0;
    }

    public static Task<int> InstallCheck(string configPath)
    {
        var ok = true;
        Console.WriteLine($"Config path: {configPath}");

        SaytimeConfig? config = null;
        try
        {
            config = ConfigLoader.Load(configPath);
            Console.WriteLine("Config: readable");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Config: {ex.Message}");
            return Task.FromResult(1);
        }

        var errors = config.Validate();
        if (errors.Count == 0)
        {
            Console.WriteLine($"Node: {config.Node}");
        }
        else
        {
            ok = false;
            foreach (var error in errors)
            {
                Console.WriteLine($"Config error: {error}");
            }
        }

        if (Directory.Exists(config.SoundsDir))
        {
            var gsmCount = Directory.EnumerateFiles(config.SoundsDir, "*.gsm", SearchOption.AllDirectories).Count();
            Console.WriteLine($"Sounds: {gsmCount} .gsm files under {config.SoundsDir}");
            if (gsmCount == 0)
            {
                ok = false;
            }
        }
        else
        {
            ok = false;
            Console.WriteLine($"Sounds: directory missing: {config.SoundsDir}");
        }

        if (File.Exists(AppPaths.AsteriskCli))
        {
            Console.WriteLine($"Asterisk CLI: {AppPaths.AsteriskCli}");
        }
        else
        {
            ok = false;
            Console.WriteLine($"Asterisk CLI: missing {AppPaths.AsteriskCli}");
        }

        try
        {
            Directory.CreateDirectory(config.RuntimeDir);
            var probe = Path.Combine(config.RuntimeDir, $".write-test-{Environment.ProcessId}");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            Console.WriteLine($"Runtime directory: writable {config.RuntimeDir}");
        }
        catch (Exception ex)
        {
            ok = false;
            Console.WriteLine($"Runtime directory: {ex.Message}");
        }

        return Task.FromResult(ok ? 0 : 1);
    }

    private static SaytimeConfig LoadValidated(string configPath)
    {
        var config = ConfigLoader.Load(configPath);
        var errors = config.Validate();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ", errors));
        }

        return config;
    }
}
