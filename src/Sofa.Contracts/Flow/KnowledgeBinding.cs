namespace Sofa.Contracts.Flow;

public sealed record KnowledgeBinding(Guid ConnectionId, string Repository, string DecisionsFolder, string GlossaryFile);
