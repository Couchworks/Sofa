namespace Sofa.Intake.GitHub;

public sealed record IssueRef(Guid ConnectionId, string Repository, long Number);
