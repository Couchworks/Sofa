using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<Settlement>))]
public enum Settlement
{
    Fix,
    FollowUp,
    Dismiss,
}
