using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<ValidationMode>))]
public enum ValidationMode
{
    Gated,
    Autonomous,
}
