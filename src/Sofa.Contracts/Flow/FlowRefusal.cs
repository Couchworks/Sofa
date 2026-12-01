using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<FlowRefusal>))]
public enum FlowRefusal
{
    Invalid,
    NotFound,
    Taken,
}
