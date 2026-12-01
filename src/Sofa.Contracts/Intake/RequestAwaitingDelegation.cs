using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Intake;

public sealed record RequestAwaitingDelegation(
    Guid RequestId,
    Guid WorkspaceId,
    Guid ProjectId,
    string ProjectKey,
    string Title,
    RequestRef Request,
    string MarkedByGitHubLogin,
    DateTimeOffset MarkedAt);
