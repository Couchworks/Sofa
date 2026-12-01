namespace Sofa.Contracts.Intake;

public sealed record QuestionAnsweredOnRequest(
    Guid QuestionId, Guid RequestId, Guid WorkspaceId, Guid AnsweredByUserId, string Answer, DateTimeOffset AnsweredAt);
