using Sofa.Contracts.Flow;

namespace Sofa.Flow.Projects;

public sealed class Project
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required string Key { get; init; }

    public required string Name { get; set; }

    public required Guid RequestConnectionId { get; set; }

    public required string RequestRepository { get; set; }

    public required string RequestLabel { get; set; }

    public bool KeepsIssueState { get; set; }

    public required Guid CodeConnectionId { get; set; }

    public required List<string> CodeRepositories { get; set; }

    public List<string> PackageHosts { get; set; } = [];

    public string? PreviewEnvironment { get; set; }

    public ValidationMode ValidationMode { get; set; } = ValidationMode.Gated;

    public long BindingVersion { get; set; } = 1;

    public int LastWorkItemNumber { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public RequestProviderBinding Requests => new(RequestConnectionId, RequestRepository, RequestLabel, KeepsIssueState);

    public CodeProviderBinding Code => new(CodeConnectionId, CodeRepositories);

    public ProjectBound Bound => new(Id, WorkspaceId, Key, Requests, Code, BindingVersion, PreviewEnvironment);

    public void BindTo(RequestProviderBinding requests, CodeProviderBinding code)
    {
        RequestConnectionId = requests.ConnectionId;
        RequestRepository = requests.Repository;
        RequestLabel = requests.Label;
        KeepsIssueState = requests.KeepsIssueState;
        CodeConnectionId = code.ConnectionId;
        CodeRepositories = [.. code.Repositories];
        BindingVersion++;
    }

    public void PreviewIn(string? environment)
    {
        PreviewEnvironment = environment;
        BindingVersion++;
    }
}
