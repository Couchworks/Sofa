using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<PhaseEndStanding>))]
public enum PhaseEndStanding
{
    WentOn,
    AwaitsApproval,
    Approved,
    SentBack,
    Unverified,
    Verified,
}
