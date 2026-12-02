namespace Sofa.Intake.GitHub;

public sealed record WantedIssueState(string? PhaseLabel, string? PreviousPhaseLabel, bool Closed);
