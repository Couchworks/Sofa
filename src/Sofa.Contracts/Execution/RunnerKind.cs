using System.Text.Json.Serialization;

namespace Sofa.Contracts.Execution;

[JsonConverter(typeof(JsonStringEnumConverter<RunnerKind>))]
public enum RunnerKind
{
    Subscription,
    ApiKey,
}
