using System.Diagnostics;

namespace Asl3Saytime.Playback;

internal sealed class AsteriskPlayer : IAsteriskPlayer
{
    public async Task PlayLocalAsync(string node, string fileWithoutExtension, CancellationToken cancellationToken)
    {
        var result = await RunAsync($"rpt localplay {node} {fileWithoutExtension}", cancellationToken).ConfigureAwait(false);
        if (result != 0)
        {
            throw new InvalidOperationException($"Asterisk localplay failed with exit code {result}.");
        }
    }

    public async Task<bool> CanQueryCliAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(AppPaths.AsteriskCli))
        {
            return false;
        }

        try
        {
            return await RunAsync("core show version", cancellationToken).ConfigureAwait(false) == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static async Task<int> RunAsync(string command, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo
        {
            FileName = AppPaths.AsteriskCli,
            ArgumentList = { "-rx", command },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the Asterisk CLI.");
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return process.ExitCode;
    }
}
