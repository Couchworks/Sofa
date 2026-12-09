using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace Sofa.Execution.Workers;

public sealed class DockerWorkerNetwork(IOptions<WorkerOptions> options, ILogger<DockerWorkerNetwork> logger)
{
    public const string RelayLabel = "sofa.egress-relay";

    private const int TriesWhileTheRelayStarts = 10;

    private static readonly TimeSpan AContainerHasItsAddressWithin = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _placing = new(1, 1);

    private readonly ConcurrentDictionary<string, (string Address, IReadOnlyList<string> BeyondTheDefaults)> _letThrough = new();

    private bool _relayHoldsWhatIsLetThrough;

    private string Workers => options.Value.Network;

    private string Egress => options.Value.EgressNetwork;

    private string Relay => $"{Workers}-relay";

    public async Task<WorkerPlacement> PlaceAsync(IReadOnlyList<string> beyondTheDefaults, CancellationToken cancellation)
    {
        var agentGateway = new Uri(options.Value.AgentGatewayAddress
            ?? throw new InvalidOperationException($"Execution needs {WorkerOptions.Section}:AgentGatewayAddress, where the egress relay reaches the Agent Gateway."));
        var hosts = WhatWorkersReach.Hosts;
        var configuration = EgressRelay.Configuration(hosts, agentGateway);
        var fingerprint = EgressRelay.FingerprintOf(configuration);

        await _placing.WaitAsync(cancellation);
        try
        {
            await EnsureNetworkAsync(Workers, internalOnly: true, cancellation);
            await EnsureNetworkAsync(Egress, internalOnly: false, cancellation);
            await EnsureRelayAsync(configuration, fingerprint, cancellation);
            if (!_relayHoldsWhatIsLetThrough)
            {
                await WriteWhatIsLetThroughAsync(cancellation);
            }

            var address = EgressRelay.AddressIn((await DockerAsync(AddressOnTheWorkersNetwork(Relay), cancellation)).Output);
            if (address is null)
            {
                throw new InvalidOperationException($"The egress relay {Relay} has no address on {Workers}.");
            }

            return EgressRelay.PlacementBehind(Workers, address, hosts, beyondTheDefaults);
        }
        finally
        {
            _placing.Release();
        }
    }

    public async Task LetThroughAsync(string container, IReadOnlyList<string> beyondTheDefaults, CancellationToken cancellation)
    {
        var address = await AddressOfAsync(container, cancellation);
        await _placing.WaitAsync(cancellation);
        try
        {
            var leftByAnotherRun = _letThrough.Where(each => each.Key != container && each.Value.Address == address).Select(each => each.Key).ToList();
            foreach (var left in leftByAnotherRun)
            {
                _letThrough.TryRemove(left, out _);
            }

            if (beyondTheDefaults.Count > 0)
            {
                _letThrough[container] = (address, beyondTheDefaults);
            }

            if (leftByAnotherRun.Count > 0 || beyondTheDefaults.Count > 0)
            {
                await WriteWhatIsLetThroughAsync(cancellation);
            }

            if (beyondTheDefaults.Count > 0)
            {
                logger.LogInformation("The egress relay lets {Container} at {Address} through to {BeyondTheDefaults}",
                    container, address, string.Join(", ", beyondTheDefaults));
            }
        }
        finally
        {
            _placing.Release();
        }
    }

    public async Task StopLettingThroughAsync(string container, CancellationToken cancellation)
    {
        if (!_letThrough.ContainsKey(container))
        {
            return;
        }

        await _placing.WaitAsync(cancellation);
        try
        {
            _letThrough.TryRemove(container, out _);
            await WriteWhatIsLetThroughAsync(cancellation);
        }
        finally
        {
            _placing.Release();
        }
    }

    public async Task<string> AddressOfAsync(string container, CancellationToken cancellation)
    {
        using var within = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        within.CancelAfter(AContainerHasItsAddressWithin);
        try
        {
            while (true)
            {
                var seen = await DockerAsync(AddressOnTheWorkersNetwork(container), within.Token);
                if (seen.ExitCode == 0 && EgressRelay.AddressIn(seen.Output) is { } address)
                {
                    return address;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(200), within.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new InvalidOperationException($"{container} had no address on {Workers} within {AContainerHasItsAddressWithin}.");
        }
    }

    public IReadOnlyList<string> AddressOnTheWorkersNetwork(string container) =>
        ["inspect", "--format", $"{{{{(index .NetworkSettings.Networks \"{Workers}\").IPAddress}}}}", container];

    private async Task WriteWhatIsLetThroughAsync(CancellationToken cancellation)
    {
        var entries = EgressRelay.RunsEntries(_letThrough.Values.ToDictionary(each => each.Address, each => each.BeyondTheDefaults));
        var written = (ExitCode: -1, Output: "");
        for (var attempt = 1; attempt <= TriesWhileTheRelayStarts && written.ExitCode != 0; attempt++)
        {
            if (attempt > 1)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(300), cancellation);
            }

            written = await DockerAsync(
            [
                "exec", "--env", "SOFA_RUNS_ENTRIES", Relay, "sh", "-c", EgressRelay.TakingRunsEntries("SOFA_RUNS_ENTRIES"),
            ], cancellation, new Dictionary<string, string> { ["SOFA_RUNS_ENTRIES"] = entries });
        }

        if (written.ExitCode != 0)
        {
            throw new InvalidOperationException($"The egress relay {Relay} couldn't take what it lets through: {written.Output}");
        }

        _relayHoldsWhatIsLetThrough = true;
    }

    public async Task RemoveAsync(CancellationToken cancellation)
    {
        await DockerAsync(["rm", "--force", Relay], cancellation);
        await DockerAsync(["network", "rm", Egress], cancellation);
        await DockerAsync(["network", "rm", Workers], cancellation);
    }

    private async Task EnsureNetworkAsync(string name, bool internalOnly, CancellationToken cancellation)
    {
        if ((await DockerAsync(["network", "inspect", name], cancellation)).ExitCode == 0)
        {
            return;
        }

        List<string> create = ["network", "create", "--label", $"{RelayLabel}={Workers}"];
        if (internalOnly)
        {
            create.Add("--internal");
        }

        create.Add(name);
        var created = await DockerAsync(create, cancellation);
        if (created.ExitCode != 0 && (await DockerAsync(["network", "inspect", name], cancellation)).ExitCode != 0)
        {
            throw new InvalidOperationException($"Docker couldn't create the network {name}: {created.Output}");
        }
    }

    private async Task EnsureRelayAsync(string configuration, string fingerprint, CancellationToken cancellation)
    {
        var seen = await DockerAsync(
            ["inspect", "--format", $"{{{{index .Config.Labels \"{RelayLabel}\"}}}} {{{{.State.Running}}}}", Relay], cancellation);
        if (seen.ExitCode == 0 && seen.Output.Trim() == $"{fingerprint} true")
        {
            return;
        }

        await DockerAsync(["rm", "--force", Relay], cancellation);
        _relayHoldsWhatIsLetThrough = _letThrough.IsEmpty;
        var started = await DockerAsync(
        [
            "run", "--detach", "--name", Relay, "--restart", "unless-stopped",
            "--network", Egress,
            $"--add-host={EgressRelay.BoxAsTheRelaySeesIt}:host-gateway",
            "--label", $"{RelayLabel}={fingerprint}",
            "--env", "SOFA_RELAY_CONFIGURATION",
            "--entrypoint", "sh",
            options.Value.RelayImage,
            "-c", EgressRelay.Starting("SOFA_RELAY_CONFIGURATION"),
        ], cancellation, new Dictionary<string, string> { ["SOFA_RELAY_CONFIGURATION"] = configuration });
        if (started.ExitCode != 0)
        {
            throw new InvalidOperationException($"Docker couldn't start the egress relay {Relay}: {started.Output}");
        }

        var connected = await DockerAsync(["network", "connect", Workers, Relay], cancellation);
        if (connected.ExitCode != 0)
        {
            throw new InvalidOperationException($"Docker couldn't put the egress relay on {Workers}: {connected.Output}");
        }

        logger.LogInformation("Started the egress relay {Relay} between {Workers} and {Egress} ({Fingerprint})", Relay, Workers, Egress, fingerprint);
    }

    internal static async Task<(int ExitCode, string Output)> DockerAsync(
        IReadOnlyList<string> arguments, CancellationToken cancellation, IReadOnlyDictionary<string, string>? environment = null)
    {
        var start = new ProcessStartInfo("docker") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        foreach (var (name, value) in environment ?? new Dictionary<string, string>())
        {
            start.Environment[name] = value;
        }

        using var docker = Process.Start(start) ?? throw new InvalidOperationException("Docker didn't start.");
        var output = docker.StandardOutput.ReadToEndAsync(cancellation);
        var errors = docker.StandardError.ReadToEndAsync(cancellation);
        await docker.WaitForExitAsync(cancellation);
        return (docker.ExitCode, await output + await errors);
    }
}
