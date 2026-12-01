using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Records;

public sealed record ContributionToKeep(Guid WorkItemId, PhaseName Phase, Guid AgentId, string Outcome, string Markdown);
