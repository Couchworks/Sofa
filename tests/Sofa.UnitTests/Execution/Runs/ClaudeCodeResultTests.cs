using Sofa.Contracts.Execution;
using Sofa.Execution.Runs;

namespace Sofa.UnitTests.Execution.Runs;

public class ClaudeCodeResultTests
{
    private const string ResultOfASubscriptionRun = """
        {"type":"result","subtype":"success","is_error":false,"num_turns":1,"duration_ms":1503,"duration_api_ms":1366,"total_cost_usd":0.0026493700000000003,"result":"ok","usage":{"input_tokens":2,"cache_creation_input_tokens":12644,"cache_read_input_tokens":11837,"output_tokens":4},"modelUsage":{"claude-haiku-5-5":{"inputTokens":2,"outputTokens":4,"cacheReadInputTokens":11837,"cacheCreationInputTokens":12644,"webSearchRequests":0,"costUSD":0.0026493700000000003,"contextWindow":1000000,"costBasis":"list"}},"credential_expires_at":"2026-12-28T04:58:53.906Z"}
        """;

    [Fact]
    public void A_result_gives_its_turns_duration_cost_and_tokens_per_model()
    {
        var figures = ClaudeCodeResult.FiguresIn(ResultOfASubscriptionRun, atApiPrices: true)!;

        Assert.Equal((1, 1503L, 0.0026493700000000003m, true), (figures.Turns, figures.DurationMs, figures.Cost, figures.AtApiPrices));
        Assert.Equivalent(new[] { new ModelTokens("claude-haiku-5-5", 2, 4, 11837, 12644) }, figures.Models, strict: true);
    }

    [Fact]
    public void A_result_of_a_Run_with_subagents_gives_every_model_it_used()
    {
        const string line = """
            {"type":"result","subtype":"success","num_turns":12,"duration_ms":90000,"total_cost_usd":1.25,"modelUsage":{"claude-opus-5-5":{"inputTokens":10,"outputTokens":2000,"cacheReadInputTokens":300000,"cacheCreationInputTokens":40000,"costUSD":1.2},"claude-haiku-5-5":{"inputTokens":5,"outputTokens":100,"cacheReadInputTokens":0,"cacheCreationInputTokens":900,"costUSD":0.05}}}
            """;

        var figures = ClaudeCodeResult.FiguresIn(line, atApiPrices: false)!;

        Assert.Equal(["claude-opus-5-5", "claude-haiku-5-5"], figures.Models.Select(m => m.Model));
        Assert.False(figures.AtApiPrices);
    }

    [Fact]
    public void A_Run_that_failed_still_gives_the_figures_of_its_result()
    {
        const string line = """{"type":"result","subtype":"error_max_turns","is_error":true,"num_turns":50,"duration_ms":600000,"total_cost_usd":3.5}""";

        var figures = ClaudeCodeResult.FiguresIn(line, atApiPrices: false)!;

        Assert.Equal((50, 600000L, 3.5m), (figures.Turns, figures.DurationMs, figures.Cost));
        Assert.Empty(figures.Models);
    }

    [Theory]
    [InlineData("""{"type":"assistant","message":{"content":[{"type":"text","text":"\"type\":\"result\""}]}}""")]
    [InlineData("""{"type":"system","subtype":"init","model":"claude-haiku-5-5"}""")]
    [InlineData("not JSON at all")]
    [InlineData("""["type","result"]""")]
    [InlineData("")]
    public void A_line_that_is_not_a_result_gives_no_figures(string line) =>
        Assert.Null(ClaudeCodeResult.FiguresIn(line, atApiPrices: false));
}
