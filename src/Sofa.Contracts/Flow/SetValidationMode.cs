namespace Sofa.Contracts.Flow;

public sealed record SetValidationMode(Guid WorkspaceId, string Key, ValidationMode Mode);
