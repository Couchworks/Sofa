using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<AgentRegistrationState>))]
public enum AgentRegistrationState
{
    Pending,
    Registered,
    Refused,
}
