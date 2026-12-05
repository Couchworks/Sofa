using Sofa.Code.GitHub;
using Sofa.Code.MergeQueue;
using Sofa.Code.Repositories;
using Sofa.Contracts.Code;

namespace Sofa.Code.Pushes;

public static class PushRules
{
    public const string Branches = "refs/heads/";

    public static bool IsByTheApp(Pushed push, string? appBot) =>
        appBot is not null && string.Equals(push.By, appBot, StringComparison.OrdinalIgnoreCase);

    public static bool IsLive(RepositoryGrant grant, DateTimeOffset now) => grant.RunEndedAt is null && grant.ExpiresAt > now;

    public static PushVerdict Judge(Pushed push, IEnumerable<RepositoryGrant> grants, DateTimeOffset now)
    {
        var inTheRepository = grants
            .Where(grant => IsLive(grant, now) && grant.Repositories.Contains(push.Repository, StringComparer.OrdinalIgnoreCase))
            .ToList();
        var pushers = inTheRepository.Where(grant => grant.Access == RepositoryAccess.PushItsOwnBranch).ToList();
        if (pushers.Any(grant => MayPush(grant, push.Ref)))
        {
            return PushVerdict.Allow;
        }

        var what = push.Deleted ? "deleted" : push.Created ? "created" : "pushed to";
        return new PushVerdict(false, pushers.Select(grant => grant.RunId).ToList(),
            $"Sofa's GitHub App {what} {push.Ref} in {push.Repository}, which is no running Run's own branch.");
    }

    private static bool MayPush(RepositoryGrant grant, string gitRef) =>
        gitRef == Branches + grant.OwnBranch || grant.AlsoPushes.Any(branch => gitRef == Branches + branch);

    public static Undoing UndoingOf(Pushed push) =>
        push.Created || push.Before == GitHubRepositories.NoCommit ? Undoing.DeleteTheRef
        : push.Deleted || push.After == GitHubRepositories.NoCommit ? Undoing.CreateTheRefAgain
        : Undoing.PutTheRefBack;

    public static string PutBackTo(Pushed push) =>
        UndoingOf(push) == Undoing.DeleteTheRef ? GitHubRepositories.NoCommit : push.Before;

    public static bool IsMadeByCode(PushByCode made, Pushed push) =>
        string.Equals(made.Repository, push.Repository, StringComparison.OrdinalIgnoreCase)
        && made.Ref == push.Ref
        && made.LeavesItAt == push.After;

    public static bool AwaitsAMergeInto(Pushed push, IEnumerable<QueuedMerge> queued) =>
        queued.Any(merge => merge.MergingSince is not null
            && string.Equals(merge.Repository, push.Repository, StringComparison.OrdinalIgnoreCase)
            && push.Ref == Branches + merge.IntoBranch);

    public static bool AwaitsCodesMergesInto(Pushed push, IEnumerable<IntegrationBranchUnderMerge> making) =>
        making.Any(branch => string.Equals(branch.Repository, push.Repository, StringComparison.OrdinalIgnoreCase)
            && push.Ref == Branches + branch.Branch);

    public const int MostTimesAPushAwaitsAMerge = 20;

    public static readonly TimeSpan APushAwaitsAMergeFor = TimeSpan.FromSeconds(3);
}
