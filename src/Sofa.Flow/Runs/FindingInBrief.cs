namespace Sofa.Flow.Runs;

public sealed record FindingInBrief(
    int Number,
    int Round,
    string ReviewerName,
    string Title,
    string Detail,
    bool Blocking,
    string? Place,
    string? SettledAs,
    string? Reason,
    int? FixRound);
