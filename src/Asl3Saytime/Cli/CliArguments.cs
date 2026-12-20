namespace Asl3Saytime.Cli;

internal sealed class CliArguments
{
    public string? Command { get; init; }
    public string? ConfigPath { get; init; }
    public bool ShowHelp { get; init; }

    public static CliArguments Parse(string[] args)
    {
        string? command = null;
        string? configPath = null;
        var showHelp = args.Length == 0;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg is "-h" or "--help" or "help")
            {
                showHelp = true;
                continue;
            }

            if (arg is "--config")
            {
                if (i + 1 >= args.Length)
                {
                    throw new ArgumentException("--config requires a path.");
                }

                configPath = args[++i];
                continue;
            }

            if (arg.StartsWith("--config=", StringComparison.Ordinal))
            {
                configPath = arg["--config=".Length..];
                continue;
            }

            if (arg.StartsWith('-'))
            {
                throw new ArgumentException($"Unknown option '{arg}'.");
            }

            if (command is not null)
            {
                throw new ArgumentException($"Unexpected argument '{arg}'.");
            }

            command = arg;
        }

        return new CliArguments
        {
            Command = command,
            ConfigPath = configPath,
            ShowHelp = showHelp || command is null
        };
    }
}
