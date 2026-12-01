using System.Text.Json.Serialization;

namespace Sofa.Contracts.Identity;

[JsonConverter(typeof(JsonStringEnumConverter<AgentOwnerKind>))]
public enum AgentOwnerKind
{
    User,
    Team,
}
