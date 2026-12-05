namespace Sofa.Contracts.Flow;

public sealed record FileACorrection(
    Guid WorkspaceId, string ProjectKey, string WorkItemKey, string WhatToChange, IReadOnlyList<int> FailedChecks, Guid ByUserId);
