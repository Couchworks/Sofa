using Sofa.Contracts.Execution;

namespace Sofa.Execution.Runs;

public sealed class TokenPrices
{
    private const decimal TokensPerPrice = 1_000_000m;

    public decimal Input { get; set; }

    public decimal CacheRead { get; set; }

    public decimal CacheWritten { get; set; }

    public decimal Output { get; set; }

    public decimal CostOf(ModelTokens tokens) =>
        (tokens.Input * Input + tokens.CacheRead * CacheRead + tokens.CacheWritten * CacheWritten + tokens.Output * Output) / TokensPerPrice;
}
