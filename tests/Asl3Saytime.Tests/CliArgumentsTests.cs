using Asl3Saytime.Cli;

namespace Asl3Saytime.Tests;

public class CliArgumentsTests
{
    [Fact]
    public void Parses_command_and_config_path()
    {
        var parsed = CliArguments.Parse(["--config", "saytime.json", "status"]);
        Assert.Equal("status", parsed.Command);
        Assert.Equal("saytime.json", parsed.ConfigPath);
        Assert.False(parsed.ShowHelp);
    }

    [Fact]
    public void Shows_help_when_no_command_is_given()
    {
        var parsed = CliArguments.Parse([]);
        Assert.True(parsed.ShowHelp);
        Assert.Null(parsed.Command);
    }
}
