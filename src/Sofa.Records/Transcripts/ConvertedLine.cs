namespace Sofa.Records.Transcripts;

public sealed record ConvertedLine(IReadOnlyList<ConvertedEntry> Entries, IReadOnlyList<ToolResultArrived> Results, DateTimeOffset? At)
{
    public static ConvertedLine Nothing { get; } = new([], [], null);
}
