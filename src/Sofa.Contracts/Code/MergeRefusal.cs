using System.Text.Json.Serialization;

namespace Sofa.Contracts.Code;

[JsonConverter(typeof(JsonStringEnumConverter<MergeRefusal>))]
public enum MergeRefusal
{
    HeadMoved,
    Conflicting,
    NotMerged,
}
