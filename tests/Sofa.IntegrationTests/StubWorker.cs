using System.Collections.Concurrent;
using System.Diagnostics;

namespace Sofa.IntegrationTests;

public static class StubWorker
{
    public const string Image = "sofa-stub-worker";

    public const decimal CostOfARun = 0.0123m;

    public static readonly DateTimeOffset ChatGptLastRefreshed = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static readonly ConcurrentBag<string> VolumesMade = [];

    public static TestRuns.Figures Figures(string model, bool atApiPrices) =>
        new(3, 4200, CostOfARun, atApiPrices, [new TestRuns.ModelTokens(model, 12, 345, 6789, 1011)]);

    public static async Task BuildAsync(CancellationToken cancellation)
    {
        var (exitCode, output) = await Docker.RunAsync(["build", "--quiet", "--tag", Image, StubWorkerDirectory()], cancellation);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Couldn't build the stub Worker image: {output}");
        }
    }

    public static async Task SignInOnTheVolumeAsync(string volume, CancellationToken cancellation)
    {
        VolumesMade.Add(volume);
        var (exitCode, output) = await Docker.RunAsync(
            ["run", "--rm", "--volume", $"{volume}:/claude", Image, "claude", "sign-in-on-the-volume"], cancellation);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Couldn't sign the stub in on {volume}: {output}");
        }
    }

    public static async Task SignInToChatGptOnTheVolumeAsync(string volume, CancellationToken cancellation)
    {
        VolumesMade.Add(volume);
        var (exitCode, output) = await Docker.RunAsync(
            ["run", "--rm", "--volume", $"{volume}:/codex", Image, "codex", "sign-in-on-the-volume", ChatGptLastRefreshed.ToString("O")], cancellation);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Couldn't sign the stub of Codex in on {volume}: {output}");
        }
    }

    public static void WillMake(string volume) => VolumesMade.Add(volume);

    public static async Task KillAsync(Guid runId, CancellationToken cancellation)
    {
        var (exitCode, output) = await Docker.RunAsync(["kill", $"sofa-run-{runId}"], cancellation);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Couldn't kill Run {runId}'s container: {output}");
        }
    }

    public static async Task RemoveTheWorkerNetworkAsync(int agentGatewayPort)
    {
        var network = $"sofa-workers-{agentGatewayPort}";
        await Docker.RunAsync(["rm", "--force", $"{network}-relay"], CancellationToken.None);
        await Docker.RunAsync(["network", "rm", $"{network}-egress"], CancellationToken.None);
        await Docker.RunAsync(["network", "rm", network], CancellationToken.None);
    }

    public static async Task RemoveTheVolumesMadeAsync()
    {
        foreach (var volume in VolumesMade.Distinct())
        {
            await Docker.RunAsync(["volume", "rm", "--force", volume], CancellationToken.None);
        }
    }

    private static string StubWorkerDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Sofa.slnx")))
            {
                return Path.Combine(directory.FullName, "tests", "stub-worker");
            }
        }

        throw new InvalidOperationException("Couldn't find the repository, and the stub Worker in it.");
    }
}
