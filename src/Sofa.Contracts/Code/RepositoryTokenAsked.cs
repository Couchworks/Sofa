using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Code;

public sealed record RepositoryTokenAsked(
    Guid WorkspaceId, Guid ProjectId, Sandbox Sandbox, string OwnBranch, IReadOnlyList<string>? AlsoPushes = null);
