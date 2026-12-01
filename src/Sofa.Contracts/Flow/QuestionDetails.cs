namespace Sofa.Contracts.Flow;

public sealed record QuestionDetails(
    Guid Id,
    Guid RunId,
    PhaseName Phase,
    string Text,
    DateTimeOffset AskedAt,
    string? Answer,
    Guid? AnsweredByUserId,
    DateTimeOffset? AnsweredAt);
