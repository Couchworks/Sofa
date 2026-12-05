namespace Sofa.Intake.GitHub;

public sealed record IssueLabeled(
    string Repository, long Number, string Title, string Url, string Label, GitHubAccountInPayload By, IReadOnlyList<string>? Labels = null);
