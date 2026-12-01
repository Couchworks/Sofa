using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record RunRetriedByAUser(
    Guid RunId, Guid RetryOf, Guid WorkspaceId, Guid WorkItemId, PhaseName Phase, Guid ByUserId, DateTimeOffset At);
