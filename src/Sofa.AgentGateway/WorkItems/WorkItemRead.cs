using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Records;

namespace Sofa.AgentGateway.WorkItems;

public sealed record WorkItemRead(
    RunDetails Run, WorkItemDetails WorkItem, RequestRead Request, IReadOnlyList<ContributionDetails> Contributions, RootRead? Root = null,
    ProposalsRead? Proposals = null);
