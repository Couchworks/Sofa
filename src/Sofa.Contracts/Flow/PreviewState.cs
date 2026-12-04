using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<PreviewState>))]
public enum PreviewState
{
    Ready,
    Failed,
}
