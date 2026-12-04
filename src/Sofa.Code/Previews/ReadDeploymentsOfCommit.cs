namespace Sofa.Code.Previews;

public sealed record ReadDeploymentsOfCommit(Guid ProjectId, string Repository, long Number, string Commit);
