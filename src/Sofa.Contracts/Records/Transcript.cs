using System.ComponentModel;

namespace Sofa.Contracts.Records;

public sealed record Transcript(
    Guid RunId,
    IReadOnlyList<TranscriptEntry> Entries,
    [property: Description("The last line of the Run's output read into these entries: pass it as `after` to read only what came since.")]
    int ReadUpToLine);
