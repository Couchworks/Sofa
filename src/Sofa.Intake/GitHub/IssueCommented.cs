namespace Sofa.Intake.GitHub;

public sealed record IssueCommented(string Repository, long Number, long CommentId, string Body, GitHubAccountInPayload By);
