namespace Sofa.Flow.Runs;

public sealed record FollowUpInBrief(string FollowsUpKey, int Finding, string Title, string Detail, string? Place, string? Reason);
