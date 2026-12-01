using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<Pattern>))]
public enum Pattern
{
    Solo,
    Panel,
    ReviewAndTriage,
}
