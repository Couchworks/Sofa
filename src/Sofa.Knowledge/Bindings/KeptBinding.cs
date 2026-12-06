namespace Sofa.Knowledge.Bindings;

public sealed class KeptBinding
{
    public required Guid ProjectId { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required string ProjectKey { get; init; }

    public bool Keeps { get; set; }

    public Guid ConnectionId { get; set; }

    public string Repository { get; set; } = "";

    public string DecisionsFolder { get; set; } = "";

    public string GlossaryFile { get; set; } = "";

    public long Version { get; set; }

    public long PushesSeen { get; set; }
}
