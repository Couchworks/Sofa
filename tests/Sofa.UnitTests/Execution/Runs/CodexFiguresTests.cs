using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Runs;

namespace Sofa.UnitTests.Execution.Runs;

public class CodexFiguresTests
{
    private static readonly PriceTable Prices = new()
    {
        [Vendor.OpenAI] = new Dictionary<string, TokenPrices>
        {
            ["gpt-6.1-terra"] = new() { Input = 1.00m, CacheRead = 0.05m, CacheWritten = 1.25m, Output = 5.00m },
        },
    };

    private static readonly string[] ARun =
    [
        """{"type":"thread.started","thread_id":"t"}""",
        """{"type":"turn.started"}""",
        """{"type":"item.completed","item":{"id":"item_0","type":"reasoning","text":"Reading the Brief."}}""",
        """{"type":"item.completed","item":{"id":"item_1","type":"agent_message","text":"Reading the Work Item."}}""",
        """{"type":"item.started","item":{"id":"item_2","type":"mcp_tool_call","server":"sofa","tool":"read_work_item","status":"in_progress"}}""",
        """{"type":"item.completed","item":{"id":"item_2","type":"mcp_tool_call","server":"sofa","tool":"read_work_item","status":"completed"}}""",
        """{"type":"item.completed","item":{"id":"item_3","type":"command_execution","command":"ls","exit_code":0,"status":"completed"}}""",
        """{"type":"item.completed","item":{"id":"item_4","type":"mcp_tool_call","server":"sofa","tool":"finish","status":"completed"}}""",
        """{"type":"turn.completed","usage":{"input_tokens":1200000,"cached_input_tokens":800000,"cache_write_input_tokens":100000,"output_tokens":300000,"reasoning_output_tokens":120000}}""",
    ];

    private static CodexFigures Read(IEnumerable<string> lines)
    {
        var figures = new CodexFigures();
        foreach (var line in lines)
        {
            figures.Read(line);
        }

        return figures;
    }

    [Fact]
    public void A_Codex_Run_counts_each_step_its_agent_took_as_a_turn_and_keeps_the_duration_Execution_timed()
    {
        var figures = Read(ARun).Of("gpt-6.1-terra", TimeSpan.FromSeconds(42.5), Prices, atApiPrices: false)!;

        Assert.Equal((4, 42_500L, false), (figures.Turns, figures.DurationMs, figures.AtApiPrices));
    }

    [Fact]
    public void Its_tokens_are_kept_under_the_model_it_started_with_its_cached_and_written_input_apart_from_the_rest()
    {
        var figures = Read(ARun).Of("gpt-6.1-terra", TimeSpan.FromSeconds(1), Prices, atApiPrices: true)!;

        Assert.Equivalent(new[] { new ModelTokens("gpt-6.1-terra", 300_000, 300_000, 800_000, 100_000) }, figures.Models, strict: true);
    }

    [Fact]
    public void Its_cost_is_each_kind_of_token_at_the_price_table_s_price_per_million_for_its_model()
    {
        var figures = Read(ARun).Of("gpt-6.1-terra", TimeSpan.FromSeconds(1), Prices, atApiPrices: true)!;

        Assert.Equal((1.965m, false), (figures.Cost, figures.Unpriced));
    }

    [Fact]
    public void A_model_missing_from_the_price_table_keeps_its_tokens_and_no_cost()
    {
        var figures = Read(ARun).Of("gpt-6.9-nova", TimeSpan.FromSeconds(1), Prices, atApiPrices: true)!;

        Assert.Equal((0m, true, 300_000L), (figures.Cost, figures.Unpriced, figures.Models.Single().Output));
    }

    [Fact]
    public void The_thread_s_total_is_taken_from_the_last_turn_completed_and_not_added_up()
    {
        string[] twice =
        [
            """{"type":"turn.completed","usage":{"input_tokens":100,"cached_input_tokens":0,"output_tokens":10,"reasoning_output_tokens":0}}""",
            """{"type":"turn.completed","usage":{"input_tokens":300,"cached_input_tokens":100,"output_tokens":30,"reasoning_output_tokens":0}}""",
        ];

        var figures = Read(twice).Of("gpt-6.1-terra", TimeSpan.Zero, Prices, atApiPrices: false)!;

        Assert.Equivalent(new[] { new ModelTokens("gpt-6.1-terra", 200, 30, 100, 0) }, figures.Models, strict: true);
    }

    [Fact]
    public void A_Run_whose_turn_failed_or_whose_output_was_cut_off_keeps_no_figures()
    {
        Assert.Null(Read(ARun[..^1].Append("""{"type":"turn.failed","error":{"message":"stream disconnected"}}""")).Of("gpt-6.1-terra", TimeSpan.Zero, Prices, false));
        Assert.Null(Read(["not json", """{"type":"turn.completed"}"""]).Of("gpt-6.1-terra", TimeSpan.Zero, Prices, false));
    }
}
