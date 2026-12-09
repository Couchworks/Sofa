using Sofa.Contracts.Flow;

namespace Sofa.Execution.Runs;

public sealed class PriceTable : Dictionary<Vendor, Dictionary<string, TokenPrices>>
{
    public const string Section = "Prices";

    public TokenPrices? For(Vendor vendor, string model) =>
        TryGetValue(vendor, out var models) && models.TryGetValue(model, out var prices) ? prices : null;
}
