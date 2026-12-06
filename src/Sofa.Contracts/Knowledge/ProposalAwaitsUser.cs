namespace Sofa.Contracts.Knowledge;

public sealed record ProposalAwaitsUser(
    Guid ProposalId,
    Guid WorkspaceId,
    Guid ProjectId,
    string ProjectKey,
    string WorkItemKey,
    string Heading,
    DateTimeOffset Since);
