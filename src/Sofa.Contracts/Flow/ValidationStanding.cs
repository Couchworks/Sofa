using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<ValidationStanding>))]
public enum ValidationStanding
{
    Accepted,
    Unverified,
}
