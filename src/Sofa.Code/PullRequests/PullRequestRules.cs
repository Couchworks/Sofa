using System.Text.RegularExpressions;
using Sofa.Code.GitHub;
using Sofa.Code.Publishes;
using Sofa.Contracts.Code;

namespace Sofa.Code.PullRequests;

public static class PullRequestRules
{
    public static SeenPullRequest Seen(PullRequestOnGitHub read, DateTimeOffset now) => new(
        read.Title ?? "",
        read.HtmlUrl ?? "",
        read.Head?.Ref ?? "",
        read.Base?.Ref ?? "",
        read.Base?.Repo?.DefaultBranch ?? "",
        StateOf(read.State == "open", read.Merged),
        read.ClosedAt ?? read.CreatedAt ?? now,
        read.Head?.Sha,
        MergerOf(read.MergedBy));

    public static GitHubMerger? MergerOf(AccountOnGitHub? account) =>
        account is { Login: { Length: > 0 } login, Type: "User" } ? new GitHubMerger(account.Id, login) : null;

    public static string? WorkItemKeyIn(string projectKey, string title, string headBranch)
    {
        if (PublishRules.IsAPublishBranch(headBranch))
        {
            return null;
        }

        var key = new Regex($@"(?<![A-Za-z0-9]){Regex.Escape(projectKey)}-(?<number>[1-9][0-9]*)(?![A-Za-z0-9])", RegexOptions.IgnoreCase);
        var match = key.Match(title) is { Success: true } inTitle ? inTitle : key.Match(headBranch);
        return match.Success ? $"{projectKey.ToUpperInvariant()}-{match.Groups["number"].Value}" : null;
    }

    public static PullRequestState StateOf(bool open, bool merged) =>
        merged ? PullRequestState.Merged : open ? PullRequestState.Open : PullRequestState.ClosedUnmerged;

    public static IPullRequestEvent? EventForChange(PullRequestState? before, KeptPullRequest now) =>
        before == now.State
            ? null
            : now.State switch
            {
                PullRequestState.Open => new PullRequestOpened(now.AsRead),
                PullRequestState.Merged => new PullRequestMerged(now.AsRead, now.Merger),
                PullRequestState.ClosedUnmerged => new PullRequestClosedUnmerged(now.AsRead),
                _ => null,
            };

    public const int MostTimesAskedWhetherItMerges = 6;

    public static readonly TimeSpan AsksWhetherItMergesEvery = TimeSpan.FromSeconds(3);

    public static bool AsksAgain(int asked) => asked < MostTimesAskedWhetherItMerges;

    public static IPullRequestEvent? EventForMerging(KeptPullRequest kept, bool? mergeable)
    {
        if (kept.State != PullRequestState.Open || mergeable is not { } merges || kept.Merges == merges)
        {
            return null;
        }

        var before = kept.Merges;
        kept.Merges = merges;
        return merges
            ? before is null ? null : new PullRequestMergeable(kept.AsRead)
            : new PullRequestConflicting(kept.AsRead);
    }

    public static void Apply(KeptPullRequest kept, SeenPullRequest seen, string workItemKey)
    {
        if (IsOlderThanItsMerge(kept, seen))
        {
            return;
        }

        kept.WorkItemKey = workItemKey;
        kept.Title = seen.Title;
        kept.Url = seen.Url;
        kept.HeadBranch = seen.HeadBranch;
        kept.BaseBranch = seen.BaseBranch;
        kept.DefaultBranch = seen.DefaultBranch;
        kept.State = seen.State;
        kept.HeadSha = seen.HeadSha ?? kept.HeadSha;
        kept.MergedByAccountId = seen.MergedBy?.AccountId ?? kept.MergedByAccountId;
        kept.MergedByLogin = seen.MergedBy?.Login ?? kept.MergedByLogin;
        kept.ClosedAt = seen.State == PullRequestState.Open ? null : kept.ClosedAt ?? seen.At;
    }

    private static bool IsOlderThanItsMerge(KeptPullRequest kept, SeenPullRequest seen) =>
        kept.State == PullRequestState.Merged && seen.State != PullRequestState.Merged;
}
