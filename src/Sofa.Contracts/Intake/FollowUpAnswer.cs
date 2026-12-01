namespace Sofa.Contracts.Intake;

public sealed record FollowUpAnswer(Guid WorkspaceId, Guid WorkItemId, int Finding, string Url);
