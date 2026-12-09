using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record MapLevel(Guid WorkspaceId, Vendor Vendor, Level Level, string Model, ReasoningEffort? ReasoningEffort);
