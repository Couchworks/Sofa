using System.Diagnostics;

namespace Sofa.Cli;

public sealed class DockerOnThisBox : IDocker
{
    public async Task<int> RunAttachedToTheTerminalAsync(IReadOnlyList<string> arguments, CancellationToken cancellation)
    {
        using var docker = Process.Start(StartInfo(arguments, captureOutput: false))
            ?? throw new InvalidOperationException("Docker didn't start.");
        await docker.WaitForExitAsync(cancellation);
        return docker.ExitCode;
    }

    public async Task<(int ExitCode, string Output)> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellation)
    {
        using var docker = Process.Start(StartInfo(arguments, captureOutput: true))
            ?? throw new InvalidOperationException("Docker didn't start.");
        var output = docker.StandardOutput.ReadToEndAsync(cancellation);
        var errors = docker.StandardError.ReadToEndAsync(cancellation);
        await docker.WaitForExitAsync(cancellation);
        await errors;
        return (docker.ExitCode, await output);
    }

    private static ProcessStartInfo StartInfo(IReadOnlyList<string> arguments, bool captureOutput)
    {
        var start = new ProcessStartInfo("docker")
        {
            UseShellExecute = false,
            RedirectStandardOutput = captureOutput,
            RedirectStandardError = captureOutput,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        return start;
    }
}
