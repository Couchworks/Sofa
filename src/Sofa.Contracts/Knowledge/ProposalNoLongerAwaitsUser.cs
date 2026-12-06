namespace Sofa.Contracts.Knowledge;

public sealed record ProposalNoLongerAwaitsUser(Guid ProposalId, Guid WorkspaceId, DateTimeOffset At);
