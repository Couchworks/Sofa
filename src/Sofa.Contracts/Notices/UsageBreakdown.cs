using System.Text.Json.Serialization;

namespace Sofa.Contracts.Notices;

[JsonConverter(typeof(JsonStringEnumConverter<UsageBreakdown>))]
public enum UsageBreakdown
{
    Project,
    Agent,
    Runner,
    Team,
    Vendor,
    Model,
}
