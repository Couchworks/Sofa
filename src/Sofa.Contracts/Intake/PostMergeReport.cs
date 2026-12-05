using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Intake;

public sealed record PostMergeReport(
    Guid RequestId,
    string WorkItemKey,
    string PullRequestUrl,
    ValidationStanding? Standing = null,
    Guid? AcceptedByUserId = null,
    string? AcceptedByGitHubLogin = null,
    bool OfAFollowUp = false);
