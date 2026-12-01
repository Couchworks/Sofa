using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Intake;

public sealed record PostReport(Guid RequestId, string WorkItemKey, PhaseName Phase, string Summary, string Detail, bool OfAChild = false);

public sealed record PostSplitReport(Guid RequestId, string WorkItemKey, IReadOnlyList<ChildInTheSplit> Children);

public sealed record ChildInTheSplit(string Key, string Title, IReadOnlyList<string> BlockedBy);

public sealed record PostIntegratedReport(
    Guid RequestId, string WorkItemKey, string IntegrationBranch, IReadOnlyList<string> Children, string PullRequestUrl);

public sealed record PostMergeReport(Guid RequestId, string WorkItemKey, string PullRequestUrl);

public sealed record AskOnRequest(Guid QuestionId, Guid RequestId, string WorkItemKey, PhaseName Phase, string Question);

public sealed record RequestAwaitingDelegation(
    Guid RequestId,
    Guid WorkspaceId,
    Guid ProjectId,
    string ProjectKey,
    string Title,
    RequestRef Request,
    string MarkedByGitHubLogin,
    DateTimeOffset MarkedAt);

public sealed record QuestionAnsweredOnRequest(
    Guid QuestionId, Guid RequestId, Guid WorkspaceId, Guid AnsweredByUserId, string Answer, DateTimeOffset AnsweredAt);

public sealed record RequestNow(Guid RequestId, string Repository, long Number, string Url, string Title, string Body, string State);

public sealed record CloseQuestionOnRequest(
    Guid QuestionId,
    Guid RequestId,
    string WorkItemKey,
    PhaseName Phase,
    string Question,
    Guid AnsweredByUserId,
    string Answer,
    DateTimeOffset AnsweredAt);
