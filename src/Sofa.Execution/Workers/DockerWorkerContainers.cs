using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Sofa.Execution.Workers;

public sealed class DockerWorkerContainers
{
    public static IReadOnlyList<string> RunArguments(WorkerContainerSpec spec)
    {
        List<string> arguments = ["run", "--rm", "--interactive", "--name", spec.Name, "--network", spec.Network.Name];
        foreach (var (host, address) in spec.Network.HostsAt)
        {
            arguments.Add($"--add-host={host}:{address}");
        }

        foreach (var (name, value) in spec.Labels)
        {
            arguments.AddRange(["--label", $"{name}={value}"]);
        }

        if (spec.User is { } user)
        {
            arguments.AddRange(["--user", user]);
        }

        if (spec.Volume is { } volume)
        {
            arguments.AddRange(["--volume", $"{volume.Name}:{volume.MountedAt}"]);
        }

        foreach (var name in spec.Environment.Keys)
        {
            arguments.AddRange(["--env", name]);
        }

        arguments.Add(spec.Image);
        arguments.AddRange(spec.Command);
        return arguments;
    }

    public static IReadOnlyList<string> ExecArguments(
        string container, IReadOnlyList<string> command, IReadOnlyDictionary<string, string>? environment)
    {
        List<string> arguments = ["exec"];
        foreach (var name in environment?.Keys ?? [])
        {
            arguments.AddRange(["--env", name]);
        }

        return [.. arguments, container, .. command];
    }

    public Task<DockerWorkerContainer> StartAsync(WorkerContainerSpec spec, CancellationToken cancellation)
    {
        var start = Docker(RunArguments(spec));
        start.RedirectStandardInput = true;
        foreach (var (name, value) in spec.Environment)
        {
            start.Environment[name] = value;
        }

        var process = Process.Start(start) ?? throw new InvalidOperationException("Docker didn't start.");
        return Task.FromResult(new DockerWorkerContainer(process, spec.Name, this));
    }

    public async Task RemoveAsync(string name, CancellationToken cancellation)
    {
        using var docker = Process.Start(Docker(["rm", "--force", name])) ?? throw new InvalidOperationException("Docker didn't start.");
        await Task.WhenAll(docker.StandardOutput.ReadToEndAsync(cancellation), docker.StandardError.ReadToEndAsync(cancellation));
        await docker.WaitForExitAsync(cancellation);
    }

    internal static ProcessStartInfo Docker(IReadOnlyList<string> arguments)
    {
        var start = new ProcessStartInfo("docker")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        return start;
    }
}
