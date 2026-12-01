using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record CreateTeamRunner(
    Guid RunnerId,
    Guid WorkspaceId,
    string Name,
    Vendor Vendor,
    Guid ByUserId,
    int RunsAtOnce,
    Guid ApiKeyId);
