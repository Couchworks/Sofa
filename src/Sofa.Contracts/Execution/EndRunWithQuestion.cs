namespace Sofa.Contracts.Execution;

public sealed record EndRunWithQuestion(Guid RunId, Guid AgentId, Guid QuestionId, string Question);
