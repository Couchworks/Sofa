using System.Text.Json.Serialization;
using Sofa.Contracts.Code;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<WaitKind>))]
public enum WaitKind
{
    Question,
    Approval,
    RunGoneWrong,
    PullRequestClosedUnmerged,
    PullRequestConflicting,
    FixRoundsRunOut,
    MergeRefused,
    PreviewNotReady,
    Validation,
    AcceptedToMerge,
}
