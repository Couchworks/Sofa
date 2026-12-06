using Sofa.Contracts.Knowledge;

namespace Sofa.Contracts.Intake;

public sealed record PostPublishReport(Guid RequestId, string WorkItemKey, string PullRequestUrl, IReadOnlyList<PublishedProposal> Proposals);
