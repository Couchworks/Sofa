using Sofa.Contracts.Records;

namespace Sofa.AgentGateway.WorkItems;

public sealed record RootRead(string Key, IReadOnlyList<ContributionDetails> SpecAndPlan);
