namespace Sofa.Contracts.Flow;

public sealed record ChooseValidationMode(Guid WorkspaceId, string ProjectKey, string WorkItemKey, ValidationMode? Mode, Guid ByUserId);
