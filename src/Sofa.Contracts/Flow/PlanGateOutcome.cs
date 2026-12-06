using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<PlanGateOutcome>))]
public enum PlanGateOutcome
{
    WentOn,
    Approved,
    SentBack,
}
