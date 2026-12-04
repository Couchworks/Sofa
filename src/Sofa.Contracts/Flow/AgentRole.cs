using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<AgentRole>))]
public enum AgentRole
{
    Triager,
    Lead,
    Builder,
    Planner,
    Reviewer,
    Integrator,
    Showcaser,
}
