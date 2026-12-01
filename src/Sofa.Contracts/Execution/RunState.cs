using System.Text.Json.Serialization;

namespace Sofa.Contracts.Execution;

[JsonConverter(typeof(JsonStringEnumConverter<RunState>))]
public enum RunState
{
    Waiting,
    Running,
    Finished,
    Failed,
    Lost,
    Stopped,
    Refused,
}
