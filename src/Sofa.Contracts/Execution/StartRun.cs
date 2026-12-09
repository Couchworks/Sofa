using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record StartRun(
    Guid RunId,
    Guid WorkspaceId,
    Guid ProjectId,
    Guid WorkItemId,
    PhaseName Phase,
    Guid AgentId,
    Level Level,
    Vendor? PinnedVendor,
    IReadOnlyList<Vendor> VendorOrder,
    Sandbox Sandbox,
    Guid DelegatingUserId,
    Priority Priority,
    string Brief,
    int RetryLimit,
    string? WorkItemKey = null,
    IReadOnlyList<string>? PackageHosts = null,
    PatternStep Step = PatternStep.Solo,
    IReadOnlyList<int>? FindingsToSettle = null,
    string? StartsFrom = null,
    IReadOnlyList<string>? AlsoPushes = null,
    string? PreviewAddress = null,
    bool KeepsKnowledge = false);
