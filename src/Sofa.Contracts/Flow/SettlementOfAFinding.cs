using System.ComponentModel;

namespace Sofa.Contracts.Flow;

public sealed record SettlementOfAFinding(
    [property: Description("The Finding's number, as the Brief lists it.")] int Finding,
    [property: Description("`fix`, `follow-up` or `dismiss`.")] string As,
    [property: Description("Why it is settled so, in Markdown.")] string Reason);
