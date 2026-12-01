using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Intake;

public sealed record AskOnRequest(Guid QuestionId, Guid RequestId, string WorkItemKey, PhaseName Phase, string Question);
