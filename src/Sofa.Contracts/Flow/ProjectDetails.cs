namespace Sofa.Contracts.Flow;

public sealed record ProjectDetails(
    Guid Id,
    string Key,
    string Name,
    RequestProviderBinding Requests,
    CodeProviderBinding Code,
    IReadOnlyList<PhaseDetails> Phases,
    IReadOnlyList<AgentDetails> Agents,
    IReadOnlyList<string> PackageHosts,
    IReadOnlyList<Vendor> VendorOrder,
    string? PreviewEnvironment = null,
    ValidationMode ValidationMode = ValidationMode.Gated,
    KnowledgeBinding? Knowledge = null);
