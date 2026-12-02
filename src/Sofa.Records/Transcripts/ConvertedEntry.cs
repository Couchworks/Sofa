using System.Text.Json.Nodes;
using Sofa.Contracts.Records;

namespace Sofa.Records.Transcripts;

public sealed record ConvertedEntry(
    TranscriptRole Role,
    string? Text = null,
    string? ToolUseId = null,
    string? ToolName = null,
    JsonNode? ToolInput = null,
    string? ToolResult = null);
