using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Code;

public sealed record KeepTheIssueOpenOnMerge(Guid WorkspaceId, Guid ProjectId, string WorkItemKey, string Repository, long Number, RequestRef Issue);
