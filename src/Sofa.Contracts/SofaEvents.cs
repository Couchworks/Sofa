namespace Sofa.Contracts;

public static class SofaEvents
{
    public const string GitHubEventReceived = "github-event-received";
    public const string RunEnded = "run-ended";
    public const string SubscriptionSignedOut = "subscription-signed-out";
    public const string ProjectBound = "project-bound";
    public const string RequestAwaitingDelegation = "request-awaiting-delegation";
    public const string QuestionAnsweredOnRequest = "question-answered-on-request";
    public const string WorkItemEnteredPhase = "work-item-entered-phase";
    public const string WorkItemReachedMainBranch = "work-item-reached-main-branch";
    public const string PullRequestOpened = "pull-request-opened";
    public const string PullRequestMerged = "pull-request-merged";
    public const string PullRequestClosedUnmerged = "pull-request-closed-unmerged";
    public const string PullRequestConflicting = "pull-request-conflicting";
    public const string PullRequestMergeable = "pull-request-mergeable";
    public const string PreviewReady = "preview-ready";
    public const string PreviewFailed = "preview-failed";
    public const string PullRequestHeadSeen = "pull-request-head-seen";
    public const string MergeStarted = "merge-started";
    public const string PushOutsideItsSandboxCaught = "push-outside-its-sandbox-caught";
    public const string WorkItemAwaitsUser = "work-item-awaits-user";
    public const string WorkItemNoLongerAwaitsUser = "work-item-no-longer-awaits-user";
    public const string WorkItemChanged = "work-item-changed";
    public const string RunChanged = "run-changed";
    public const string RunRetriedByAUser = "run-retried-by-a-user";
    public const string SubscriptionSignInSeen = "subscription-sign-in-seen";
    public const string InboxChanged = "inbox-changed";
    public const string PlanLeftItsGate = "plan-left-its-gate";
    public const string ProposalAwaitsUser = "proposal-awaits-user";
    public const string ProposalNoLongerAwaitsUser = "proposal-no-longer-awaits-user";
    public const string KnowledgePublished = "knowledge-published";
    public const string PublishAwaitsAdmin = "publish-awaits-admin";
    public const string PublishNoLongerAwaitsAdmin = "publish-no-longer-awaits-admin";
}
