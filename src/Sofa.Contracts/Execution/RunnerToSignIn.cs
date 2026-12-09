using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record RunnerToSignIn(Guid Id, Guid WorkspaceId, string Name, RunnerKind Kind, string? WorkerVolume, Vendor Vendor);
