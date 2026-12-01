namespace Sofa.Contracts.Flow;

public sealed record AnswerQuestion(
    Guid WorkspaceId, string ProjectKey, string WorkItemKey, Guid QuestionId, Guid ByUserId, string Answer);
