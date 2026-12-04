using Sofa.Code.PullRequests;
using Sofa.Contracts.Code;

namespace Sofa.Code.Previews;

public static class PreviewRules
{
    public const string NoAddress = "The deployment succeeded without naming the Preview's address.";

    public static bool Follows(KeptPullRequest pull) =>
        pull is { State: PullRequestState.Open, HeadSha: not null }
        && pull.DefaultBranch != ""
        && pull.BaseBranch == pull.DefaultBranch;

    public static PullRequestHeadSeen? HeadSeen(KeptPullRequest pull) =>
        Follows(pull) ? new PullRequestHeadSeen(pull.WorkspaceId, pull.ProjectId, pull.ProjectKey, pull.WorkItemKey, pull.HeadSha!) : null;

    public static bool IsNewerThanKept(KeptPreviewStatus? kept, DeploymentStatusSeen seen) => kept is null || seen.StatusId > kept.StatusId;

    public static KeptPreviewStatus Keep(KeptPreviewStatus? kept, DeploymentStatusSeen seen)
    {
        var status = kept ?? new KeptPreviewStatus
        {
            Id = Guid.CreateVersion7(),
            Repository = seen.Repository,
            Environment = seen.Environment,
            Commit = seen.Commit,
        };
        status.StatusId = seen.StatusId;
        status.State = seen.State;
        status.Address = seen.Address;
        status.LogUrl = seen.LogUrl;
        status.Description = seen.Description;
        status.At = seen.At;
        return status;
    }

    public static object? EventFor(KeptPreviewStatus status, KeptPullRequest pull, string previewEnvironment)
    {
        if (!Follows(pull) || status.Commit != pull.HeadSha || !IsTheEnvironment(status.Environment, previewEnvironment))
        {
            return null;
        }

        return status.State switch
        {
            "success" when status.Address is { Length: > 0 } address =>
                new PreviewReady(pull.WorkspaceId, pull.ProjectId, pull.ProjectKey, pull.WorkItemKey, status.Commit, address),
            "success" => Failed(status, pull, NoAddress),
            "failure" or "error" => Failed(status, pull, status.Description),
            _ => null,
        };
    }

    public static bool IsTheEnvironment(string environment, string previewEnvironment) =>
        string.Equals(environment, previewEnvironment, StringComparison.OrdinalIgnoreCase);

    public static bool ReadsDeploymentsOf(KeptPullRequest pull) => Follows(pull) && pull.DeploymentsReadOfCommit != pull.HeadSha;

    public static void ReadingDeploymentsOf(KeptPullRequest pull) => pull.DeploymentsReadOfCommit = pull.HeadSha;

    private static PreviewFailed Failed(KeptPreviewStatus status, KeptPullRequest pull, string? description) =>
        new(pull.WorkspaceId, pull.ProjectId, pull.ProjectKey, pull.WorkItemKey, status.Commit, description, status.LogUrl);
}
