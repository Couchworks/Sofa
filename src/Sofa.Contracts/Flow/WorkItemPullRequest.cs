using Sofa.Contracts.Code;

namespace Sofa.Contracts.Flow;

public sealed record WorkItemPullRequest(
    string Repository, long Number, string Url, PullRequestState State, bool IntoDefaultBranch, string BaseBranch = "");
