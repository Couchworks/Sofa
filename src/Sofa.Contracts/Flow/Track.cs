using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<Track>))]
public enum Track
{
    Small,
    Full,
}
