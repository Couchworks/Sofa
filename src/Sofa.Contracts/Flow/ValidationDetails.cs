namespace Sofa.Contracts.Flow;

public sealed record ValidationDetails(
    ValidationMode Mode,
    bool ModeChosenForTheRequest,
    string? Head,
    ValidationStanding? Standing,
    AcceptDetails? Accept,
    bool MergeStarted);
