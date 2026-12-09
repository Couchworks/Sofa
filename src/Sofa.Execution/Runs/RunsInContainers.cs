using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Data;
using Sofa.Execution.Runners;
using Sofa.Execution.Workers.Codex;
using Sofa.Execution.Workers;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Execution.Runs;

public sealed class RunsInContainers(
    IServiceScopeFactory scopes,
    DockerWorkerContainers containers,
    DockerWorkerNetwork network,
    DockerForwarders forwarders,
    RunChanges changes,
    IOptions<WorkerOptions> options,
    IOptions<PriceTable> prices,
    TimeProvider time,
    ILogger<RunsInContainers> logger)
{
    private readonly ConcurrentDictionary<Guid, WatchedRun> _watched = new();
    private readonly CancellationTokenSource _stopping = new();

    public void Launch(Run run, Runner runner)
    {
        var watched = new WatchedRun(CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token));
        if (!_watched.TryAdd(run.Id, watched))
        {
            return;
        }

        watched.Ran = Task.Run(() => RunAsync(run, runner, watched));
    }

    public async Task StopAsync(Guid runId, CancellationToken cancellation)
    {
        if (!_watched.TryGetValue(runId, out var watched))
        {
            return;
        }

        watched.StopAsked = true;
        if (watched.Container is { } container)
        {
            await container.StopAsync(cancellation);
        }
    }

    public void EndedByItsAgent(Guid runId)
    {
        if (_watched.TryGetValue(runId, out var watched))
        {
            watched.EndAfter(options.Value.GraceAfterTheRunEnds);
        }
    }

    public async Task<CopiedOut> CopyOutAsync(Guid runId, string path, CancellationToken cancellation)
    {
        if (!_watched.TryGetValue(runId, out var watched) || watched.Container is not { } container)
        {
            return new CopiedOut.Refused("The Run's container is no longer there to copy its attachments from.");
        }

        var inside = RunRules.InTheWorkingDirectory(path)
            ?? throw new ArgumentException($"{path} is not in the working directory.", nameof(path));
        var output = await container.RunInsideAsync(
            WorkerCommand.CopyingOutAttachment(inside, RunLimits.LargestAttachment), RunLimits.LargestAttachment + 1, cancellation);
        return output switch
        {
            { CutShort: true } or { Output.LongLength: > RunLimits.LargestAttachment } =>
                new CopiedOut.Refused($"{path} is larger than an attachment may be, {RunLimits.LargestAttachment} bytes."),
            { ExitCode: 0 } => new CopiedOut.Copied(new AttachmentCopied(Path.GetFileName(inside), output.Output)),
            { ExitCode: WorkerCommand.AttachmentOutsideTheWorkingDirectory } =>
                new CopiedOut.Refused($"{path} leads out of your working directory, {WorkerCommand.WorkingDirectory}, so Sofa doesn't attach it."),
            _ => new CopiedOut.Refused($"There is no file {path} in your working directory, {WorkerCommand.WorkingDirectory}."),
        };
    }

    public async Task StopEveryRunAsync()
    {
        await _stopping.CancelAsync();
        await Task.WhenAll(_watched.Values.Select(watched => watched.Ran));
        await network.RemoveAsync(CancellationToken.None);
    }

    private async Task RunAsync(Run run, Runner runner, WatchedRun watched)
    {
        var cancellation = watched.Cancellation.Token;
        try
        {
            if (await SecretsForAsync(run, runner, cancellation) is not { } secrets)
            {
                return;
            }

            var beyondTheDefaults = WorkerCommand.HostsBeyondTheDefaultsOf(run, runner);
            var placement = await network.PlaceAsync(beyondTheDefaults, cancellation);
            var forwarder = ForwardsToItsVendor(run, runner) ? await forwarders.StartAsync(run.Id, secrets.ApiKey!, cancellation) : null;
            var spec = WorkerCommand.For(run, runner, secrets, placement, options.Value, forwarder);
            await using var container = await containers.StartAsync(spec, cancellation);
            watched.Container = container;
            if (watched.StopAsked)
            {
                await container.StopAsync(cancellation);
            }

            await network.LetThroughAsync(spec.Name, beyondTheDefaults, cancellation);
            if (runner.Kind != RunnerKind.Subscription)
            {
                await container.TellAsync(WorkerCommand.GoAhead, cancellation);
            }

            using var tokenKeptFresh = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            var refreshing = KeepTheRepositoryTokenFreshAsync(run, secrets.Repositories.ExpiresAt, container, tokenKeptFresh.Token);
            try
            {
                await WatchAsync(run, runner, container, watched, cancellation);
            }
            finally
            {
                await tokenKeptFresh.CancelAsync();
                await refreshing;
            }
        }
        catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
        {
            await containers.RemoveAsync(WorkerCommand.ContainerNameOf(run.Id), CancellationToken.None);
            await changes.ChangeAsync(run.Id, (r, now) => r.Lose("Execution stopped while the Run ran.", now), CancellationToken.None);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            logger.LogInformation("Run {RunId}'s container went on {Grace} after the Run ended, so it was stopped",
                run.Id, options.Value.GraceAfterTheRunEnds);
        }
        catch (Exception failed)
        {
            logger.LogError(failed, "Run {RunId} failed in Execution", run.Id);
            await changes.ChangeAsync(run.Id, (r, now) => r.Fail($"Execution couldn't run it: {failed.Message}", now), CancellationToken.None);
        }
        finally
        {
            await EndTheOutputAsync(run, watched);
            if (ForwardsToItsVendor(run, runner))
            {
                await forwarders.RemoveAsync(run.Id, CancellationToken.None);
            }

            await StopLettingItThroughAsync(run);
            _watched.TryRemove(run.Id, out _);
            watched.Done();
        }
    }

    private static bool ForwardsToItsVendor(Run run, Runner runner) => run.Vendor == Vendor.OpenAI && runner.Kind == RunnerKind.ApiKey;

    private async Task StopLettingItThroughAsync(Run run)
    {
        try
        {
            await network.StopLettingThroughAsync(WorkerCommand.ContainerNameOf(run.Id), CancellationToken.None);
        }
        catch (InvalidOperationException failed)
        {
            logger.LogError(failed, "The egress relay may still let Run {RunId}'s address through to the hosts beyond the defaults", run.Id);
        }
    }

    private async Task<RunSecrets?> SecretsForAsync(Run run, Runner runner, CancellationToken cancellation)
    {
        await using var scope = scopes.CreateAsyncScope();
        var issued = await scope.ServiceProvider.GetRequiredService<IdentityRunTokens>().RequestAsync(run.Id, run.AgentId, cancellation);
        if (issued is not RunTokenOutcome.Issued { Token: var runToken })
        {
            var reason = (issued as RunTokenOutcome.Refused)?.Reason ?? "it gave no reason";
            await changes.ChangeAsync(run.Id, (r, now) => r.Refuse(RefusedAs.AgentNotRegistered,
                $"Identity refused a Run token for its Agent {run.AgentId}: {reason}", now), cancellation);
            return null;
        }

        var repositories = await scope.ServiceProvider.GetRequiredService<CodeRepositoryTokens>().ForAsync(run, cancellation);
        if (repositories.Token is not { } repositoryToken)
        {
            await changes.ChangeAsync(run.Id, (r, now) => r.Refuse(RefusedAs.NoRepositoryToken,
                $"Code gave no token for the Project's Repositories: {repositories.Problem}", now), cancellation);
            return null;
        }

        if (runner.Kind == RunnerKind.Subscription)
        {
            return new RunSecrets(runToken, ApiKey: null, repositoryToken);
        }

        var apiKey = await scope.ServiceProvider.GetRequiredService<ConnectionsApiKeys>()
            .OpenForAsync(run.Id, run.WorkspaceId, runner.ApiKeyId!.Value, cancellation);
        if (apiKey is null)
        {
            await changes.ChangeAsync(run.Id, (r, now) => r.Refuse(RefusedAs.ApiKeyUnavailable,
                $"Connections has no API key for {runner.Name}.", now), cancellation);
            return null;
        }

        return new RunSecrets(runToken, apiKey, repositoryToken);
    }

    private Task EndTheOutputAsync(Run run, WatchedRun watched)
    {
        var figures = watched.Codex is { } codex && watched.AgentStartedAt is { } startedAt
            ? codex.Of(run.Model!, time.GetElapsedTime(startedAt), prices.Value, watched.AtApiPrices)
            : watched.Figures;
        return changes.ChangeAsync(run.Id, (r, _) => r.EndOutput(figures), CancellationToken.None);
    }

    private async Task WatchAsync(Run run, Runner runner, DockerWorkerContainer container, WatchedRun watched, CancellationToken cancellation)
    {
        using var longestRun = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        longestRun.CancelAfter(options.Value.LongestRun);
        await using var transcript = new TranscriptToRecords(run, scopes);
        var signInToCheck = runner.Kind == RunnerKind.Subscription;
        var startedItsAgent = !signInToCheck;
        watched.AtApiPrices = runner.Kind == RunnerKind.Subscription;
        watched.Codex = run.Vendor == Vendor.OpenAI ? new CodexFigures() : null;
        watched.AgentStartedAt = startedItsAgent ? time.GetTimestamp() : null;
        try
        {
            await foreach (var line in container.ReadLinesAsync(longestRun.Token))
            {
                if (signInToCheck)
                {
                    signInToCheck = false;
                    startedItsAgent = await CheckTheSignInAsync(run, runner, container, line, longestRun.Token);
                    watched.AgentStartedAt = startedItsAgent ? time.GetTimestamp() : null;
                    continue;
                }

                if (watched.Codex is { } codex)
                {
                    codex.Read(line);
                }
                else
                {
                    watched.Figures = ClaudeCodeResult.FiguresIn(line, watched.AtApiPrices) ?? watched.Figures;
                }

                transcript.Add(line);
            }
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            await container.StopAsync(CancellationToken.None);
            await transcript.DisposeAsync();
            await EndTheOutputAsync(run, watched);
            await changes.ChangeAsync(run.Id, (r, now) => r.Fail($"It ran longer than {options.Value.LongestRun}, so it was stopped.", now), CancellationToken.None);
            return;
        }

        var exit = await container.WaitForExitAsync(cancellation);
        await transcript.DisposeAsync();
        await EndTheOutputAsync(run, watched);
        if (!startedItsAgent)
        {
            return;
        }

        await changes.ChangeAsync(run.Id, (r, now) => r.Fail(WhyItFailed(exit), now), cancellation);
    }

    private async Task KeepTheRepositoryTokenFreshAsync(
        Run run, DateTimeOffset expiresAt, DockerWorkerContainer container, CancellationToken cancellation)
    {
        try
        {
            while (true)
            {
                await Task.Delay(RepositoryTokenRefresh.DueIn(expiresAt, time.GetUtcNow(), options.Value.RefreshRepositoryTokenBefore),
                    time, cancellation);
                expiresAt = await RefreshTheRepositoryTokenAsync(run, container, cancellation)
                    ?? RepositoryTokenRefresh.TryAgainAt(time.GetUtcNow(), options.Value.RefreshRepositoryTokenBefore);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
    }

    private async Task<DateTimeOffset?> RefreshTheRepositoryTokenAsync(Run run, DockerWorkerContainer container, CancellationToken cancellation)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var fresh = await scope.ServiceProvider.GetRequiredService<CodeRepositoryTokens>().ForAsync(run, cancellation);
            if (fresh.Token is not { } token)
            {
                logger.LogWarning("Code gave no fresh Repository token for Run {RunId}: {Problem}", run.Id, fresh.Problem);
                return null;
            }

            var replaced = await container.RunInsideAsync(WorkerCommand.ReplacingTheRepositoryToken(), RepositoryTokenRefresh.MostOutputRead,
                cancellation, new Dictionary<string, string> { [WorkerCommand.FreshRepositoryToken] = token.Token });
            if (replaced.ExitCode != 0)
            {
                logger.LogWarning("Run {RunId}'s container didn't take its fresh Repository token: exit code {ExitCode}", run.Id, replaced.ExitCode);
                return null;
            }

            logger.LogInformation("Refreshed Run {RunId}'s Repository token, until {ExpiresAt}", run.Id, token.ExpiresAt);
            return token.ExpiresAt;
        }
        catch (Exception failed) when (failed is not OperationCanceledException)
        {
            logger.LogWarning(failed, "Couldn't refresh Run {RunId}'s Repository token", run.Id);
            return null;
        }
    }

    public static string WhyItFailed(WorkerExit exit) =>
        $"Its container ended with exit code {exit.ExitCode} before the Run was ended"
        + (string.IsNullOrWhiteSpace(exit.LastErrors) ? "." : $": {exit.LastErrors.Trim()}");

    private async Task<bool> CheckTheSignInAsync(Run run, Runner runner, DockerWorkerContainer container, string statusLine, CancellationToken cancellation)
    {
        var seen = runner.Vendor == Vendor.OpenAI ? CodexLoginStatus.Read(statusLine) : ClaudeAuthStatus.Read(statusLine);
        await using (var scope = scopes.CreateAsyncScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IDbContextOutbox<ExecutionDb>>();
            if (seen is not null && await outbox.DbContext.Runners.FindAsync([runner.Id], cancellation) is { } recorded)
            {
                recorded.Saw(seen, time.GetUtcNow());
                if (recorded.SignInSeen is { } signInSeen)
                {
                    await outbox.PublishAsync(signInSeen);
                }

                await outbox.SaveChangesAndFlushMessagesAsync(cancellation);
            }
        }

        if (seen is { SignedIn: true })
        {
            await container.TellAsync(WorkerCommand.GoAhead, cancellation);
            return true;
        }

        await container.TellAsync(WorkerCommand.DontStart, cancellation);
        await changes.ChangeAsync(run.Id, (r, now) => r.Refuse(RefusedAs.SignInAgain,
            $"Sign in again: {runner.Name}'s volume is not signed in to a subscription"
            + (seen is null ? $" ({(runner.Vendor == Vendor.OpenAI ? "Codex" : "Claude Code")} didn't say)" : "")
            + $". Run `sofa runner login {runner.Id}` on the box.", now), cancellation,
            alsoPublishedIfChanged: new SubscriptionSignedOut(run.WorkspaceId, runner.OwnerUserId!.Value, runner.Id, runner.Name, run.Id));
        return false;
    }

    private sealed class WatchedRun(CancellationTokenSource cancellation)
    {
        private readonly Lock _ending = new();
        private bool _done;

        public CancellationTokenSource Cancellation { get; } = cancellation;

        public void EndAfter(TimeSpan grace)
        {
            lock (_ending)
            {
                if (!_done)
                {
                    Cancellation.CancelAfter(grace);
                }
            }
        }

        public void Done()
        {
            lock (_ending)
            {
                _done = true;
                Cancellation.Dispose();
            }
        }

        public volatile bool StopAsked;

        public RunFigures? Figures { get; set; }

        public CodexFigures? Codex { get; set; }

        public long? AgentStartedAt { get; set; }

        public bool AtApiPrices { get; set; }

        public DockerWorkerContainer? Container { get; set; }

        public Task Ran { get; set; } = Task.CompletedTask;
    }
}
