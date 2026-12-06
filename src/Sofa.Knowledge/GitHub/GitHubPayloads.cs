using System.Text.Json;

namespace Sofa.Knowledge.GitHub;

public static class GitHubPayloads
{
    public const string Push = "push";

    private const string Branches = "refs/heads/";

    public static string? MainBranchPushedIn(string payload)
    {
        var push = JsonDocument.Parse(payload).RootElement;
        var deleted = push.TryGetProperty("deleted", out var wasDeleted) && wasDeleted.ValueKind == JsonValueKind.True;
        return !deleted
            && push.TryGetProperty("ref", out var gitRef)
            && push.TryGetProperty("repository", out var repository)
            && repository.TryGetProperty("default_branch", out var defaultBranch)
            && repository.TryGetProperty("full_name", out var fullName)
            && gitRef.GetString() == $"{Branches}{defaultBranch.GetString()}"
                ? fullName.GetString()
                : null;
    }
}
