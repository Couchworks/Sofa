namespace Sofa.Contracts.Intake;

public sealed record PostIntegratedReport(
    Guid RequestId, string WorkItemKey, string IntegrationBranch, IReadOnlyList<string> Children, string PullRequestUrl);
