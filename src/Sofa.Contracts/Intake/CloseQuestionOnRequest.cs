using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Intake;

public sealed record CloseQuestionOnRequest(
    Guid QuestionId,
    Guid RequestId,
    string WorkItemKey,
    PhaseName Phase,
    string Question,
    Guid AnsweredByUserId,
    string Answer,
    DateTimeOffset AnsweredAt);
