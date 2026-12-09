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

    public List<Vendor> VendorOrderNamed { get; set; } = [];

    public IReadOnlyList<Vendor> VendorOrder => ProjectRules.VendorOrderOf(VendorOrderNamed);

    public string? PreviewEnvironment { get; set; }

    public ValidationMode ValidationMode { get; set; } = ValidationMode.Gated;

    public Guid? KnowledgeConnectionId { get; set; }

    public string? KnowledgeRepository { get; set; }

    public string? KnowledgeDecisionsFolder { get; set; }

    public string? KnowledgeGlossaryFile { get; set; }

    public long BindingVersion { get; set; } = 1;

    public int LastWorkItemNumber { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public RequestProviderBinding Requests => new(RequestConnectionId, RequestRepository, RequestLabel, KeepsIssueState);

    public CodeProviderBinding Code => new(CodeConnectionId, CodeRepositories);

    public KnowledgeBinding? Knowledge =>
        (KnowledgeConnectionId, KnowledgeRepository, KnowledgeDecisionsFolder, KnowledgeGlossaryFile) is ({ } connectionId, { } repository, { } folder, { } glossary)
            ? new KnowledgeBinding(connectionId, repository, folder, glossary)
            : null;

    public ProjectBound Bound => new(Id, WorkspaceId, Key, Requests, Code, BindingVersion, PreviewEnvironment, Knowledge);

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

    public void KeepKnowledgeIn(KnowledgeBinding? knowledge)
    {
        KnowledgeConnectionId = knowledge?.ConnectionId;
        KnowledgeRepository = knowledge?.Repository;
        KnowledgeDecisionsFolder = knowledge?.DecisionsFolder;
        KnowledgeGlossaryFile = knowledge?.GlossaryFile;
        BindingVersion++;
    }
}
