using System.Text.Json.Serialization;

namespace Sofa.Contracts.Code;

[JsonConverter(typeof(JsonStringEnumConverter<PublishOutcome>))]
public enum PublishOutcome
{
    Opened,
    Merged,
    MainBranchMoved,
    MergeRefused,
}
