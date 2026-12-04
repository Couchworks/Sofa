using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<Sandbox>))]
public enum Sandbox
{
    ReadOnly,
    OwnBranch,
    IntegrationBranch,
    ReadOnlyOnItsBranch,
    Showcase,
}
