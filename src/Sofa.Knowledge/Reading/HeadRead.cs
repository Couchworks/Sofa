namespace Sofa.Knowledge.Reading;

public sealed class HeadRead
{
    public required Guid ProjectId { get; init; }

    public required string Repository { get; set; }

    public required string DecisionsFolder { get; set; }

    public required string GlossaryFile { get; set; }

    public required string Commit { get; set; }

    public string? Glossary { get; set; }

    public List<DecisionFile> Decisions { get; set; } = [];

    public long ReadAtPush { get; set; }

    public DateTimeOffset ReadAt { get; set; }
}
