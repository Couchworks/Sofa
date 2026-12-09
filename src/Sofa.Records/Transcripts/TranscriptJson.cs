using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sofa.Contracts.Records;

namespace Sofa.Records.Transcripts;

public static class TranscriptJson
{
    public static JsonObject? ObjectIn(string line)
    {
        try
        {
            return JsonNode.Parse(line) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static ConvertedLine KeptAsSaid(string line) =>
        new([new ConvertedEntry(TranscriptRole.System, Text: line.Trim())], [], null);

    public static string ResultText(JsonNode? content) => content switch
    {
        null => "",
        JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        JsonArray blocks => string.Join('\n', blocks.Select(block => block switch
        {
            JsonObject { } part when StringOf(part["type"]) == "text" => StringOf(part["text"]) ?? "",
            JsonObject { } part when StringOf(part["type"]) is { } kind => $"[{kind}]",
            _ => "",
        })),
        _ => content.ToJsonString(),
    };

    public static string? StringOf(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    public static DateTimeOffset? TimeOf(JsonNode? node) =>
        StringOf(node) is { } text && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)
            ? at.ToUniversalTime()
            : null;
}
