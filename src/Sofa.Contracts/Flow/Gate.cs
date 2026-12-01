using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<Gate>))]
public enum Gate
{
    Auto,
    Approve,
    ReviewAfterwards,
}
