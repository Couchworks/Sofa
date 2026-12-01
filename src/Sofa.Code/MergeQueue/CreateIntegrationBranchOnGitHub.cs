using Sofa.Contracts.Code;

namespace Sofa.Code.MergeQueue;

public sealed record CreateIntegrationBranchOnGitHub(MakeIntegrationBranch Making, Guid ConnectionId, IReadOnlyList<IntegrationBranchStart> Starts);
