using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Contracts.Knowledge;
using Sofa.Contracts.Notices;

namespace Sofa.Notices.Inbox;

public static class InboxRules
{
    public const int LongestDetail = 2000;

    public static bool StillAwaited(HeardWait? heard) => heard?.SettledAt is null;

    public static string TitleOf(string workItemKey, string? rootKey, string title) =>
        rootKey is null ? $"{workItemKey}: {title}" : $"{workItemKey} of {rootKey}: {title}";

    public static string DetailOf(string why) => why.Length <= LongestDetail ? why : why[..(LongestDetail - 1)] + "…";

    public static InboxItemKind KindOf(WaitKind kind) => kind switch
    {
        WaitKind.Question => InboxItemKind.Question,
        WaitKind.Approval => InboxItemKind.Approval,
        WaitKind.RunGoneWrong => InboxItemKind.RunGoneWrong,
        WaitKind.PullRequestClosedUnmerged => InboxItemKind.PullRequestClosedUnmerged,
        WaitKind.PullRequestConflicting => InboxItemKind.PullRequestConflicting,
        WaitKind.FixRoundsRunOut => InboxItemKind.FixRoundsRunOut,
        WaitKind.MergeRefused => InboxItemKind.MergeRefused,
        WaitKind.PreviewNotReady => InboxItemKind.PreviewNotReady,
        WaitKind.Validation => InboxItemKind.Validation,
        WaitKind.AcceptedToMerge => InboxItemKind.AcceptedToMerge,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Notices knows no such wait."),
    };

    public static InboxItem ItemFor(RequestAwaitingDelegation awaiting, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        WorkspaceId = awaiting.WorkspaceId,
        Kind = InboxItemKind.RequestAwaitingDelegation,
        For = InboxAudience.TheWorkspacesAdmins,
        SubjectId = awaiting.RequestId,
        ProjectId = awaiting.ProjectId,
        ProjectKey = awaiting.ProjectKey,
        Title = awaiting.Title,
        Detail = $"{awaiting.Request.Repository}#{awaiting.Request.Number} was labelled by {awaiting.MarkedByGitHubLogin}, " +
            "whose GitHub account is linked to no User of the Workspace, so it waits for a delegating User.",
        Url = awaiting.Request.Url,
        RaisedAt = now,
    };

    public static InboxAudience AudienceOf(WaitKind kind) => kind == WaitKind.Validation ? InboxAudience.TheProjectsUsers : InboxAudience.TheUser;

    public static string TitleOf(WorkItemAwaitsUser awaits) =>
        awaits.Kind == WaitKind.Validation
            ? $"Validate {awaits.WorkItemKey}: {awaits.Title}"
            : TitleOf(awaits.WorkItemKey, awaits.RootKey, awaits.Title);

    public static InboxItem ItemFor(WorkItemAwaitsUser awaits) => new()
    {
        Id = Guid.CreateVersion7(),
        WorkspaceId = awaits.WorkspaceId,
        Kind = KindOf(awaits.Kind),
        For = AudienceOf(awaits.Kind),
        UserId = AudienceOf(awaits.Kind) == InboxAudience.TheUser ? awaits.UserId : null,
        SubjectId = awaits.WaitId,
        ProjectId = awaits.ProjectId,
        ProjectKey = awaits.ProjectKey,
        WorkItemKey = awaits.WorkItemKey,
        Title = TitleOf(awaits),
        Detail = DetailOf(awaits.Why),
        Url = awaits.Url,
        RaisedAt = awaits.Since,
    };

    public static InboxItem ItemFor(ProposalAwaitsUser awaits) => new()
    {
        Id = Guid.CreateVersion7(),
        WorkspaceId = awaits.WorkspaceId,
        Kind = InboxItemKind.Proposal,
        For = InboxAudience.TheProjectsUsers,
        SubjectId = awaits.ProposalId,
        ProjectId = awaits.ProjectId,
        ProjectKey = awaits.ProjectKey,
        WorkItemKey = awaits.WorkItemKey,
        Title = $"Proposal from {awaits.WorkItemKey}",
        Detail = DetailOf(awaits.Heading),
        Url = $"/work-items/{awaits.WorkItemKey}",
        RaisedAt = awaits.Since,
    };

    public static InboxItem ItemFor(PublishAwaitsAdmin awaits) => new()
    {
        Id = Guid.CreateVersion7(),
        WorkspaceId = awaits.WorkspaceId,
        Kind = InboxItemKind.PublishRefused,
        For = InboxAudience.TheWorkspacesAdmins,
        SubjectId = awaits.PublishId,
        ProjectId = awaits.ProjectId,
        ProjectKey = awaits.ProjectKey,
        WorkItemKey = awaits.WorkItemKey,
        Title = $"Not Published: {awaits.Title}",
        Detail = DetailOf($"Sofa couldn't merge it: {awaits.Why.Trim().TrimEnd('.')}. Merge its pull request on GitHub to Publish it."),
        Url = awaits.PullRequestUrl,
        RaisedAt = awaits.Since,
    };

    public static HeardWait Settled(HeardWait? heard, Guid waitId, Guid workspaceId, DateTimeOffset at)
    {
        if (heard is null)
        {
            return new HeardWait { WaitId = waitId, WorkspaceId = workspaceId, SettledAt = at };
        }

        heard.SettledAt ??= at;
        return heard;
    }

    public static InboxChanged ChangeOf(InboxItem item) =>
        new(item.WorkspaceId, item.For == InboxAudience.TheUser ? item.UserId : null);
}
