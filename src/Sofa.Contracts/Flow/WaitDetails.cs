namespace Sofa.Contracts.Flow;

public sealed record WaitDetails(Guid WaitId, WaitKind Kind, string Why, DateTimeOffset Since, bool MayGoOnWithoutIt = false);
