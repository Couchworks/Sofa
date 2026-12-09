using System.Text.Json;
using System.Text.Json.Nodes;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;

namespace Sofa.Execution.Runs;

public sealed class CodexFigures
{
    private static readonly HashSet<string> ItemsThatAreNoStep = ["reasoning", "todo_list", "error"];

    private int _steps;
    private JsonObject? _threadTotal;

    public void Read(string line)
    {
        if (EventIn(line) is not { } read)
        {
            return;
        }

        var (kind, parsed) = read;
        if (kind == "item.completed" && TextIn(parsed["item"]?["type"]) is { } item && !ItemsThatAreNoStep.Contains(item))
        {
            _steps++;
        }
        else if (kind == "turn.completed" && parsed["usage"] is JsonObject usage)
        {
            _threadTotal = usage;
        }
    }

    public RunFigures? Of(string model, TimeSpan duration, PriceTable prices, bool atApiPrices)
    {
        if (_threadTotal is not { } usage)
        {
            return null;
        }

        var cacheRead = NumberIn(usage["cached_input_tokens"]);
        var cacheWritten = NumberIn(usage["cache_write_input_tokens"]);
        var tokens = new ModelTokens(
            model,
            Math.Max(0, NumberIn(usage["input_tokens"]) - cacheRead - cacheWritten),
            NumberIn(usage["output_tokens"]),
            cacheRead,
            cacheWritten);
        var priced = prices.For(Vendor.OpenAI, model);
        return new RunFigures(_steps, (long)duration.TotalMilliseconds, priced?.CostOf(tokens) ?? 0, atApiPrices, [tokens], Unpriced: priced is null);
    }

    private static (string Kind, JsonObject Parsed)? EventIn(string line)
    {
        try
        {
            return JsonNode.Parse(line) is JsonObject parsed && TextIn(parsed["type"]) is { } kind ? (kind, parsed) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? TextIn(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static long NumberIn(JsonNode? node) => node is JsonValue value && value.TryGetValue<long>(out var number) ? number : 0;
}
