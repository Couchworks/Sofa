namespace Sofa.Contracts.Flow;

public sealed record SetKnowledge(Guid WorkspaceId, string Key, bool Keeps, string? Repository, string? DecisionsFolder, string? GlossaryFile);
