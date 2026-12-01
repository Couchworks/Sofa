namespace Sofa.Contracts.Intake;

public sealed record PostMergeReport(Guid RequestId, string WorkItemKey, string PullRequestUrl);
