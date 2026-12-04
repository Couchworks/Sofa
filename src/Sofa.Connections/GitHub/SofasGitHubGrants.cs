namespace Sofa.Connections.GitHub;

public static class SofasGitHubGrants
{
    public static readonly IReadOnlyDictionary<string, string> Permissions = new Dictionary<string, string>
    {
        ["metadata"] = "read",
        ["issues"] = "write",
        ["contents"] = "write",
        ["pull_requests"] = "write",
        ["deployments"] = "read",
        ["emails"] = "read",
    };

    public static readonly IReadOnlyList<string> AccountPermissionsNoInstallationLists = ["emails"];

    public static readonly IReadOnlyList<string> Events = ["issues", "issue_comment", "pull_request", "push", "deployment_status"];
}
