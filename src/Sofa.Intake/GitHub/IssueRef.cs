namespace Sofa.Intake.GitHub;

public sealed record IssueRef(Guid ConnectionId, string Repository, long Number);

public sealed record CommentRef(IssueRef Issue, long CommentId);

public sealed record WantedIssueState(string? PhaseLabel, string? PreviousPhaseLabel, bool Closed);

public sealed record IssueNow(string Title, string Body, string State);

public sealed record IssueFiled(long Number, string Url);
