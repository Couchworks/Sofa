using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<PatternStep>))]
public enum PatternStep
{
    Solo,
    Panel,
    Synthesis,
    Comment,
    Revision,
    Triage,
}
