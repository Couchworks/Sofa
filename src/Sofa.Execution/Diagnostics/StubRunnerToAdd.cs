using Sofa.Contracts.Flow;

namespace Sofa.Execution.Diagnostics;

public sealed record StubRunnerToAdd(Guid WorkspaceId, Guid UserId, string Name, Vendor Vendor);
