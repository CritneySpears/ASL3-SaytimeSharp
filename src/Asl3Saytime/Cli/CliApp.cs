using Asl3Saytime.Config;

namespace Asl3Saytime.Cli;

internal static class CliApp
{
    public static async Task<int> RunAsync(string[] args)
    {
        try
        {
            var parsed = CliArguments.Parse(args);
            if (parsed.ShowHelp)
            {
                PrintHelp();
                return parsed.Command is null && args.Length > 0 ? 1 : 0;
            }

            var configPath = ConfigLoader.ResolvePath(parsed.ConfigPath);
            return parsed.Command switch
            {
                "announce" => await Commands.AnnounceAsync(configPath),
                "refresh" => await Commands.RefreshAsync(configPath),
                "status" => Commands.Status(configPath),
                "install-check" => await Commands.InstallCheck(configPath),
                _ => Fail($"Unknown command '{parsed.Command}'.")
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"saytime: {ex.Message}");
            return 1;
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine($"saytime: {message}");
        PrintHelp();
        return 1;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
            ASL3 Saytime — local time and weather announcements

            Usage:
              saytime [--config PATH] announce
              saytime [--config PATH] refresh
              saytime [--config PATH] status
              saytime [--config PATH] install-check

            Commands:
              announce       Build a fresh announcement and play it on the local node
              refresh        Update the weather cache only
              status         Print config, cache age, and the phrase list without playing
              install-check  Verify node, sounds, Asterisk CLI, and runtime directory access

            Config defaults to /etc/asterisk/local/saytime.json, or SAYTIME_CONFIG when set.
            """);
    }
}
