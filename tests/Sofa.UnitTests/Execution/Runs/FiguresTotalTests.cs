using Sofa.Contracts.Execution;
using Sofa.Execution.Runs;

namespace Sofa.UnitTests.Execution.Runs;

public class FiguresTotalTests
{
    private static readonly RunFigures Plan = new(9, 60000, 0.45m, AtApiPrices: false,
        [new ModelTokens("claude-opus-5-5", 10, 2000, 300000, 40000)]);

    private static readonly RunFigures Implement = new(42, 240000, 0.99m, AtApiPrices: true,
        [new ModelTokens("claude-opus-5-5", 20, 8000, 900000, 60000), new ModelTokens("claude-haiku-5-5", 5, 100, 0, 900)]);

    [Fact]
    public void A_total_adds_up_the_Runs_figures_and_their_tokens_per_model()
    {
        var total = FiguresTotal.Of([Plan, null, Implement]);

        Assert.Equal((3, 1), (total.Runs, total.RunsWithoutFigures));
        Assert.Equal((51, 300000L, 1.44m), (total.Total!.Turns, total.Total.DurationMs, total.Total.Cost));
        Assert.Equivalent(new[]
        {
            new ModelTokens("claude-opus-5-5", 30, 10000, 1200000, 100000),
            new ModelTokens("claude-haiku-5-5", 5, 100, 0, 900),
        }, total.Total.Models, strict: true);
    }

    [Fact]
    public void A_total_is_at_API_prices_when_any_of_its_Runs_is()
    {
        Assert.True(FiguresTotal.Of([Plan, Implement]).Total!.AtApiPrices);
        Assert.False(FiguresTotal.Of([Plan]).Total!.AtApiPrices);
    }

    [Fact]
    public void Runs_with_no_figures_add_up_to_no_total()
    {
        var total = FiguresTotal.Of([null, null]);

        Assert.Equal((2, 2, (RunFigures?)null), (total.Runs, total.RunsWithoutFigures, total.Total));
        Assert.Equal((0, 0, (RunFigures?)null), (FiguresTotal.Of([]).Runs, FiguresTotal.Of([]).RunsWithoutFigures, FiguresTotal.Of([]).Total));
    }
}
