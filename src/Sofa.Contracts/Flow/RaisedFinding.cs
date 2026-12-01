using System.ComponentModel;

namespace Sofa.Contracts.Flow;

public sealed record RaisedFinding(
    [property: Description("A short title naming the issue.")] string Title,
    [property: Description("The issue in Markdown: what is wrong, why it matters, and what would put it right.")] string Detail,
    [property: Description("Whether the change shouldn't reach the main branch until it is fixed.")] bool Blocking,
    [property: Description("The file it is in, from the Repository's root, when it has a place; none otherwise.")] string? File = null,
    [property: Description("The first line of its place in the file, if it has lines.")] int? FromLine = null,
    [property: Description("The last line of its place in the file, if it has lines.")] int? ToLine = null);
