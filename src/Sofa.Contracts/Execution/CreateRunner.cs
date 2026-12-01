using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record CreateRunner(
    Guid RunnerId,
    Guid WorkspaceId,
    string Name,
    RunnerKind Kind,
    Vendor Vendor,
    RunnerOwner Owner,
    int RunsAtOnce,
    Guid? ApiKeyId);
