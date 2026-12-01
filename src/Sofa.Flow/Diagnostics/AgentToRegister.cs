using Sofa.Contracts.Identity;

namespace Sofa.Flow.Diagnostics;

public sealed record AgentToRegister(Guid WorkspaceId, string Name, AgentOwner Owner);
