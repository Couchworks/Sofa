namespace Sofa.Connections.GitHub;

public sealed class GitHubRefused(Uri? request, int status, string answer)
    : Exception($"GitHub answered {status} to {request?.AbsolutePath}: {answer}")
{
    public int Status { get; } = status;
}
