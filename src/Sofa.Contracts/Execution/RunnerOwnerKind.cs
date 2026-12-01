using System.Text.Json.Serialization;

namespace Sofa.Contracts.Execution;

[JsonConverter(typeof(JsonStringEnumConverter<RunnerOwnerKind>))]
public enum RunnerOwnerKind
{
    User,
    Team,
}
