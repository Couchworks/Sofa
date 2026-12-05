namespace Sofa.Contracts.Flow;

public sealed record ValidationModeLabelled(Guid WorkspaceId, Guid RequestId, ValidationMode Mode, bool Removed);
