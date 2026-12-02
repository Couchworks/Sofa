namespace Sofa.AppGateway.Live;

public sealed record RunChangedLive(Guid RunId, Guid WorkItemId, string State);
