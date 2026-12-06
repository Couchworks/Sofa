using Sofa.Code.MergeQueue;
using Sofa.Contracts.Code;

namespace Sofa.Code.Publishes;

public sealed class KeptPublish
{
    public required Guid Id { get; init; }

    public required string Branch { get; init; }

    public required string Repository { get; init; }

    public required string WorkItemKey { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required Guid ProjectId { get; init; }

    public required Guid ConnectionId { get; init; }

    public required string FromHead { get; init; }

    public required string Commit { get; init; }

    public required string Title { get; init; }

    public required string Body { get; init; }

    public PublishState State { get; private set; } = PublishState.Committed;

    public long? Number { get; private set; }

    public string? Url { get; private set; }

    public required DateTimeOffset CommittedAt { get; init; }

    public uint Version { get; private set; }

    public PublishAnswer OpenedAnswer => new(Id, WorkspaceId, PublishOutcome.Opened, Url);

    public static KeptPublish Of(PublishKnowledge publishing, string commit, DateTimeOffset now) => new()
    {
        Id = publishing.PublishId,
        WorkspaceId = publishing.WorkspaceId,
        ProjectId = publishing.ProjectId,
        ConnectionId = publishing.ConnectionId,
        Repository = publishing.Repository,
        WorkItemKey = publishing.WorkItemKey,
        Branch = PublishRules.BranchOf(publishing.PublishId),
        FromHead = publishing.FromHead,
        Commit = commit,
        Title = publishing.Title,
        Body = publishing.Body,
        CommittedAt = now,
    };

    public void Opened(long number, string url)
    {
        if (State == PublishState.Committed)
        {
            (State, Number, Url) = (PublishState.Open, number, url);
        }
    }

    public QueuedMerge ToMerge(string intoBranch, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        WorkspaceId = WorkspaceId,
        ProjectId = ProjectId,
        ConnectionId = ConnectionId,
        Repository = Repository,
        Number = Number!.Value,
        WorkItemKey = WorkItemKey,
        IntoBranch = intoBranch,
        ExpectedHead = Commit,
        QueuedAt = now,
        PublishId = Id,
        MainBranchAt = FromHead,
    };

    public PublishAnswer? Conclude(MergeOutcome outcome, string why, string? mergeCommit)
    {
        if (State != PublishState.Open)
        {
            return null;
        }

        switch (outcome)
        {
            case MergeOutcome.Merged:
                State = PublishState.Merged;
                return new PublishAnswer(Id, WorkspaceId, PublishOutcome.Merged, Url, mergeCommit);
            case MergeOutcome.MainBranchMoved:
                State = PublishState.Withdrawn;
                return new PublishAnswer(Id, WorkspaceId, PublishOutcome.MainBranchMoved, Url, Why: why);
            case MergeOutcome.StillMerging:
                return null;
            default:
                State = PublishState.Refused;
                return new PublishAnswer(Id, WorkspaceId, PublishOutcome.MergeRefused, Url, Why: why);
        }
    }

    public PublishAnswer? MergedOnGitHub(string? mergeCommit)
    {
        if (State is not (PublishState.Open or PublishState.Refused))
        {
            return null;
        }

        State = PublishState.Merged;
        return new PublishAnswer(Id, WorkspaceId, PublishOutcome.Merged, Url, mergeCommit);
    }
}
