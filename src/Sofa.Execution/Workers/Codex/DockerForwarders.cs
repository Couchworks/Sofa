using Microsoft.Extensions.Options;

namespace Sofa.Execution.Workers.Codex;

public sealed class DockerForwarders(IOptions<WorkerOptions> options, DockerWorkerNetwork network, ILogger<DockerForwarders> logger)
{
    private const string ConfigurationVariable = "SOFA_FORWARDER_CONFIGURATION";
    private const int TriesWhileItStarts = 50;

    public async Task<RunsForwarder> StartAsync(Guid runId, string apiKey, CancellationToken cancellation)
    {
        var name = OpenAIForwarder.NameOf(runId);
        var secret = OpenAIForwarder.NewSecret();
        await DockerWorkerNetwork.DockerAsync(["rm", "--force", name], cancellation);
        var started = await DockerWorkerNetwork.DockerAsync(
        [
            "run", "--detach", "--name", name,
            "--network", options.Value.EgressNetwork,
            $"--add-host={EgressRelay.BoxAsTheRelaySeesIt}:host-gateway",
            "--label", $"{WorkerCommand.RunLabel}={runId}",
            "--env", ConfigurationVariable,
            "--entrypoint", "sh",
            options.Value.RelayImage,
            "-c", OpenAIForwarder.Starting(ConfigurationVariable),
        ], cancellation, new Dictionary<string, string> { [ConfigurationVariable] = OpenAIForwarder.Configuration(apiKey, secret, options.Value.OpenAIApi) });
        if (started.ExitCode != 0)
        {
            throw new InvalidOperationException($"Docker couldn't start the Run's forwarder {name}: {started.Output}");
        }

        var connected = await DockerWorkerNetwork.DockerAsync(["network", "connect", options.Value.Network, name], cancellation);
        if (connected.ExitCode != 0)
        {
            throw new InvalidOperationException($"Docker couldn't put the Run's forwarder {name} on {options.Value.Network}: {connected.Output}");
        }

        var address = await network.AddressOfAsync(name, cancellation);
        await UntilItAnswersAsync(name, cancellation);
        logger.LogInformation("Started the forwarder {Forwarder} of Run {RunId} at {Address}, to {OpenAI}", name, runId, address, options.Value.OpenAIApi);
        return new RunsForwarder(name, OpenAIForwarder.AddressAt(address), secret);
    }

    public Task RemoveAsync(Guid runId, CancellationToken cancellation) =>
        DockerWorkerNetwork.DockerAsync(["rm", "--force", OpenAIForwarder.NameOf(runId)], cancellation);

    private static async Task UntilItAnswersAsync(string name, CancellationToken cancellation)
    {
        for (var attempt = 1; attempt <= TriesWhileItStarts; attempt++)
        {
            var asked = await DockerWorkerNetwork.DockerAsync(
                ["exec", name, "wget", "-q", "-O", "/dev/null", $"http://127.0.0.1:{OpenAIForwarder.Port}{OpenAIForwarder.ReadyPath}"], cancellation);
            if (asked.ExitCode == 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(200), cancellation);
        }

        var logs = await DockerWorkerNetwork.DockerAsync(["logs", "--tail", "20", name], cancellation);
        throw new InvalidOperationException($"The Run's forwarder {name} didn't answer: {logs.Output.Trim()}");
    }
}
