using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

[JsonConverter(typeof(JsonStringEnumConverter<WorkItemState>))]
public enum WorkItemState
{
    AwaitsDelegation,
    Running,
    AwaitsAnswer,
    AwaitsApproval,
    AwaitsPullRequest,
    AwaitsUser,
    Blocked,
    AwaitsChildren,
    Done,
    AwaitsIntegrationBranch,
    QueuedToMerge,
    AwaitsPreview,
    AwaitsValidation,
    AwaitsTheStack,
}
