using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Records;

public sealed record AppendTranscript(
    Guid RunId,
    Guid WorkspaceId,
    int FirstLine,
    IReadOnlyList<string> Lines,
    IReadOnlyList<string>? ToolsAllowed = null,
    Vendor Vendor = Vendor.Anthropic,
    string? Model = null);
