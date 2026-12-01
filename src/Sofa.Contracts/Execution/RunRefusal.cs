using System.Text.Json.Serialization;

namespace Sofa.Contracts.Execution;

[JsonConverter(typeof(JsonStringEnumConverter<RunRefusal>))]
public enum RunRefusal
{
    Invalid,
    NotFound,
    NotNow,
}
