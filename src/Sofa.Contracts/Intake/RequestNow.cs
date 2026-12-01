namespace Sofa.Contracts.Intake;

public sealed record RequestNow(Guid RequestId, string Repository, long Number, string Url, string Title, string Body, string State);
