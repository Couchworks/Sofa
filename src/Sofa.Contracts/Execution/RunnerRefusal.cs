using System.Text.Json.Serialization;

namespace Sofa.Contracts.Execution;

[JsonConverter(typeof(JsonStringEnumConverter<RunnerRefusal>))]
public enum RunnerRefusal
{
    Invalid,
    NotFound,
    NotTheirs,
}
