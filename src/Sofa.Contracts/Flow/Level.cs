using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<Level>))]
public enum Level
{
    Easy,
    Medium,
    Hard,
}
