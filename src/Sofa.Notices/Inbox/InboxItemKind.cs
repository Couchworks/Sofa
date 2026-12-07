namespace Sofa.Notices.Inbox;

public enum InboxItemKind
{
    RequestAwaitingDelegation,
    Question,
    Approval,
    RunGoneWrong,
    PullRequestClosedUnmerged,
    SubscriptionSignInEnding,
    SubscriptionSignedOut,
    PullRequestConflicting,
    FixRoundsRunOut,
    MergeRefused,
    PreviewNotReady,
    Validation,
    AcceptedToMerge,
    Proposal,
    PublishRefused,
    RunnerBudgetNearlySpent,
    RunnerBudgetSpent,
}
