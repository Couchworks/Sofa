using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<PhaseName>))]
public enum PhaseName
{
    Triage,
    Spec,
    Plan,
    Implement,
    Review,
    Integrate,
    Showcase,
    Validate,
}
