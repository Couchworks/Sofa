using Wolverine;

namespace Sofa.Code.PullRequests;

public sealed record CheckWhetherItMerges(Guid ProjectId, string Repository, long Number, int Asked)
{
    public static object First(KeptPullRequest pull) =>
        new CheckWhetherItMerges(pull.ProjectId, pull.Repository, pull.Number, 1).DelayedFor(PullRequestRules.AsksWhetherItMergesEvery);
}
