using System.Text.Json.Nodes;
using Sofa.Contracts.Records;
using static Sofa.Records.Transcripts.TranscriptJson;

namespace Sofa.Records.Transcripts;

public static class CodexJson
{
    private static readonly string[] WhatEveryItemSaysOfItself = ["id", "type", "status"];

    public static ConvertedLine Convert(string line, IReadOnlyList<string>? toolsTheSandboxAllows = null, string? model = null)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return ConvertedLine.Nothing;
        }

        if (ObjectIn(line) is not { } parsed)
        {
            return KeptAsSaid(line);
        }

        return StringOf(parsed["type"]) switch
        {
            "thread.started" => Said(HowItStarted(toolsTheSandboxAllows ?? [], model)),
            "turn.completed" => Said("Ended: completed."),
            "turn.failed" => Said($"Ended: failed. {StringOf((parsed["error"] as JsonObject)?["message"])}".TrimEnd()),
            "error" => Said($"error: {StringOf(parsed["message"])}"),
            "item.completed" when parsed["item"] is JsonObject item => Completed(item),
            _ => ConvertedLine.Nothing,
        };
    }

    private static string HowItStarted(IReadOnlyList<string> tools, string? model) =>
        $"Codex started on {model ?? "its default model"}. Tools allowed: {(tools.Count == 0 ? "none" : string.Join(", ", tools))}.";

    private static ConvertedLine Completed(JsonObject item) => StringOf(item["type"]) switch
    {
        "agent_message" when StringOf(item["text"]) is { } said && !string.IsNullOrWhiteSpace(said) =>
            new ConvertedLine([new ConvertedEntry(TranscriptRole.Assistant, Text: said)], [], null),
        "agent_message" or "reasoning" => ConvertedLine.Nothing,
        "error" => Said($"error: {StringOf(item["message"])}"),
        "command_execution" => Call(item, "Shell", new JsonObject { ["command"] = item["command"]?.DeepClone() }, CommandResult(item)),
        "file_change" => Call(item, "FileChange", new JsonObject { ["changes"] = item["changes"]?.DeepClone() }, ChangesMade(item)),
        "mcp_tool_call" => Call(item, $"mcp__{StringOf(item["server"])}__{StringOf(item["tool"])}", item["arguments"]?.DeepClone(), ToolCallResult(item)),
        var kind => Call(item, kind ?? "item", WhatItSays(item), StringOf(item["status"]) ?? ""),
    };

    private static ConvertedLine Call(JsonObject item, string name, JsonNode? input, string result) =>
        new([new ConvertedEntry(TranscriptRole.Assistant, ToolUseId: StringOf(item["id"]), ToolName: name, ToolInput: input, ToolResult: result)], [], null);

    private static string CommandResult(JsonObject item)
    {
        var output = StringOf(item["aggregated_output"]) ?? "";
        return item["exit_code"] is JsonValue code && code.TryGetValue<int>(out var exitCode) && exitCode != 0
            ? $"{(output.Length == 0 || output.EndsWith('\n') ? output : output + "\n")}(exit code {exitCode})"
            : output;
    }

    private static string ChangesMade(JsonObject item) =>
        string.Join('\n', (item["changes"] as JsonArray)?.OfType<JsonObject>()
            .Select(change => $"{StringOf(change["kind"])} {StringOf(change["path"])}") ?? []);

    private static string ToolCallResult(JsonObject item) =>
        StringOf((item["error"] as JsonObject)?["message"]) ?? ResultText((item["result"] as JsonObject)?["content"]);

    private static JsonObject WhatItSays(JsonObject item) =>
        new(item.Where(property => !WhatEveryItemSaysOfItself.Contains(property.Key))
            .Select(property => KeyValuePair.Create(property.Key, property.Value?.DeepClone())));

    private static ConvertedLine Said(string text) => new([new ConvertedEntry(TranscriptRole.System, Text: text)], [], null);
}
