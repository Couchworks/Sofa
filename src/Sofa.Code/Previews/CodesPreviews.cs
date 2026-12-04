using Microsoft.EntityFrameworkCore;
using Sofa.Code.Bindings;
using Sofa.Code.Data;
using Sofa.Code.PullRequests;
using Sofa.Contracts.Code;

namespace Sofa.Code.Previews;

public sealed class CodesPreviews(CodeDb db, ILogger logger)
{
    public async Task<List<object>> HearAsync(DeploymentStatusSeen seen, Guid workspaceId, Guid connectionId, CancellationToken cancellation)
    {
        var bindings = (await KeptBindings.HoldingAsync(db, workspaceId, connectionId, seen.Repository, cancellation))
            .Where(b => b.PreviewEnvironment is { } environment && PreviewRules.IsTheEnvironment(seen.Environment, environment))
            .ToList();
        if (bindings.Count == 0)
        {
            logger.LogInformation("Code ignored a {State} deployment of {Commit} to {Environment} in {Repository}: no Project names it its Preview environment",
                seen.State, seen.Commit, seen.Environment, seen.Repository);
            return [];
        }

        if (await KeepAsync(seen, cancellation) is not { } status)
        {
            return [];
        }

        var told = new List<object>();
        foreach (var binding in bindings)
        {
            var pulls = await db.PullRequests
                .Where(p => p.ProjectId == binding.ProjectId && p.Repository == seen.Repository && p.HeadSha == seen.Commit)
                .ToListAsync(cancellation);
            told.AddRange(pulls.Select(pull => Tell(PreviewRules.EventFor(status, pull, binding.PreviewEnvironment!), pull)).OfType<object>());
        }

        if (told.Count == 0)
        {
            logger.LogInformation("Code kept the {State} deployment of {Commit} to {Environment} in {Repository}, telling Flow nothing yet",
                seen.State, seen.Commit, seen.Environment, seen.Repository);
        }

        return told;
    }

    public async Task<List<object>> HeadSeenAsync(KeptPullRequest pull, CodeBinding binding, CancellationToken cancellation)
    {
        if (binding.PreviewEnvironment is not { } environment || !PreviewRules.Follows(pull))
        {
            return [];
        }

        if (await KeptForAsync(pull.Repository, environment, pull.HeadSha!, cancellation) is { } status)
        {
            return Tell(PreviewRules.EventFor(status, pull, environment), pull) is { } told ? [told] : [];
        }

        if (!PreviewRules.ReadsDeploymentsOf(pull))
        {
            return [];
        }

        PreviewRules.ReadingDeploymentsOf(pull);
        return [new ReadDeploymentsOfCommit(pull.ProjectId, pull.Repository, pull.Number, pull.HeadSha!)];
    }

    public async Task<KeptPreviewStatus?> KeepAsync(DeploymentStatusSeen seen, CancellationToken cancellation)
    {
        var kept = await KeptForAsync(seen.Repository, seen.Environment, seen.Commit, cancellation);
        if (!PreviewRules.IsNewerThanKept(kept, seen))
        {
            return null;
        }

        var status = PreviewRules.Keep(kept, seen);
        if (kept is null)
        {
            db.PreviewStatuses.Add(status);
        }

        return status;
    }

    public object? Tell(object? told, KeptPullRequest pull)
    {
        switch (told)
        {
            case PreviewReady ready:
                logger.LogInformation("Code sent PreviewReady for {WorkItemKey}: {Commit} of {Repository} is at {Address}",
                    pull.WorkItemKey, ready.Commit, pull.Repository, ready.Address);
                break;
            case PreviewFailed failed:
                logger.LogInformation("Code sent PreviewFailed for {WorkItemKey}: {Commit} of {Repository} failed to deploy: {Description}",
                    pull.WorkItemKey, failed.Commit, pull.Repository, failed.Description);
                break;
        }

        return told;
    }

    private Task<KeptPreviewStatus?> KeptForAsync(string repository, string environment, string commit, CancellationToken cancellation) =>
        db.PreviewStatuses.SingleOrDefaultAsync(
            s => s.Repository == repository && s.Environment.ToLower() == environment.ToLower() && s.Commit == commit, cancellation);
}
