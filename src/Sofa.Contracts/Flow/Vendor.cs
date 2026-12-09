using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<Vendor>))]
public enum Vendor
{
    Anthropic,
    OpenAI,
}
