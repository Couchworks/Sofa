namespace Sofa.Contracts.Code;

public sealed record PublishKnowledge(
    Guid PublishId,
    Guid WorkspaceId,
    Guid ProjectId,
    Guid ConnectionId,
    string Repository,
    string WorkItemKey,
    string FromHead,
    IReadOnlyList<KnowledgeFile> Files,
    string Title,
    string Body);
