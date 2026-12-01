namespace Sofa.Contracts.Intake;

public sealed record FileFollowUp(
    Guid WorkspaceId, Guid RequestId, Guid WorkItemId, string WorkItemKey, int Finding, string Title, string Body);
