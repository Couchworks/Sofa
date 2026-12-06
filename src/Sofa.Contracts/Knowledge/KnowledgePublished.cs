namespace Sofa.Contracts.Knowledge;

public sealed record KnowledgePublished(
    Guid PublishId,
    Guid WorkspaceId,
    Guid ProjectId,
    Guid WorkItemId,
    string WorkItemKey,
    string PullRequestUrl,
    IReadOnlyList<PublishedProposal> Proposals);
