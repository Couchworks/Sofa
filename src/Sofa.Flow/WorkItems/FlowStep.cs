using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;

namespace Sofa.Flow.WorkItems;

public abstract record FlowStep
{
    public sealed record EnterPhase(PhaseName Phase) : FlowStep;

    public sealed record StartRunOf(
        PhaseName Phase, Guid RunId, Guid AgentId, PatternStep Step = PatternStep.Solo, int Round = 0, string? ResolvingConflictOf = null)
        : FlowStep;

    public sealed record ReportPhase(PhaseName Phase, Guid RunId) : FlowStep;

    public sealed record ReportMerged(WorkItemPullRequest PullRequest) : FlowStep;

    public sealed record AwaitUser(Guid WaitId, WaitKind Kind, string Why, string Url) : FlowStep;

    public sealed record StopAwaiting(Guid WaitId) : FlowStep;

    public sealed record ReachMainBranch : FlowStep;

    public sealed record FileAFollowUp(int Finding) : FlowStep;

    public sealed record ReportReview : FlowStep;

    public sealed record SplitInto(int Children) : FlowStep;

    public sealed record ChildDone : FlowStep;

    public sealed record QueueToMerge(WorkItemPullRequest PullRequest, string? Head = null) : FlowStep;

    public sealed record Unqueue(WorkItemPullRequest PullRequest) : FlowStep;

    public sealed record ReportValidation(ValidationReportKind Kind, string Head, Guid? ByUserId, string? With = null, bool AfterItsMerge = false) : FlowStep;

    public sealed record CloseTheIssueOnMerge(WorkItemPullRequest PullRequest, RequestRef? Issue = null) : FlowStep;

    public sealed record OpenRootPullRequest : FlowStep;

    public sealed record WaitForThePreview(DateTimeOffset Since) : FlowStep;

    public sealed record ReportRootPullRequest(WorkItemPullRequest PullRequest) : FlowStep;

    public sealed record CheckTheBlockers : FlowStep;

    public sealed record FileTheCorrection(string WhatToChange, IReadOnlyList<string> FailedChecks, Guid ByUserId) : FlowStep;

    public sealed record MakeItsBranch(IReadOnlyList<string> Merging) : FlowStep;

    public sealed record CheckTheStack : FlowStep;

    public sealed record CloseAsMergedWith(string Key, WorkItemPullRequest PullRequest) : FlowStep;

    public sealed record LeaveThePlansGate(Guid RunId, PlanGateOutcome Outcome, Guid? ByUserId, IReadOnlyList<Guid> HeldBack) : FlowStep;
}
