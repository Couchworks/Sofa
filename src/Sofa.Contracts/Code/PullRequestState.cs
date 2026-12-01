using System.Text.Json.Serialization;

namespace Sofa.Contracts.Code;

[JsonConverter(typeof(JsonStringEnumConverter<PullRequestState>))]
public enum PullRequestState
{
    Open,
    Merged,
    ClosedUnmerged,
}
