using System.Text.Json;
using System.Text.Json.Nodes;
using Sofa.Contracts.Execution;

namespace Sofa.Execution.Runs;

public static class ClaudeCodeResult
{
    public static RunFigures? FiguresIn(string line, bool atApiPrices)
    {
        if (ResultIn(line) is not { } result)
        {
            return null;
        }

        var models = (result["modelUsage"] as JsonObject)?
            .Where(model => model.Value is JsonObject)
            .Select(model => TokensOf(model.Key, (JsonObject)model.Value!))
            .ToList() ?? [];
        return new RunFigures(
            NumberIn<int>(result["num_turns"]), NumberIn<long>(result["duration_ms"]), NumberIn<decimal>(result["total_cost_usd"]), atApiPrices, models);
    }

    private static JsonObject? ResultIn(string line)
    {
        try
        {
            return JsonNode.Parse(line) is JsonObject { } parsed && parsed["type"] is JsonValue type && type.TryGetValue<string>(out var kind) && kind == "result"
                ? parsed
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ModelTokens TokensOf(string model, JsonObject usage) => new(
        model,
        NumberIn<long>(usage["inputTokens"]),
        NumberIn<long>(usage["outputTokens"]),
        NumberIn<long>(usage["cacheReadInputTokens"]),
        NumberIn<long>(usage["cacheCreationInputTokens"]));

    private static T NumberIn<T>(JsonNode? node) where T : struct =>
        node is JsonValue value && value.TryGetValue<T>(out var number) ? number : default;
}
