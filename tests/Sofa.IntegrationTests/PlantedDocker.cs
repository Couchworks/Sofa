using System.Diagnostics;

namespace Sofa.IntegrationTests;

public static class PlantedDocker
{
    public static async Task<(int ExitCode, string Output)> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellation)
    {
        var start = new ProcessStartInfo("docker") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var docker = Process.Start(start)!;
        var output = docker.StandardOutput.ReadToEndAsync(cancellation);
        var errors = docker.StandardError.ReadToEndAsync(cancellation);
        await docker.WaitForExitAsync(cancellation);
        return (docker.ExitCode, await output + await errors);
    }
}
