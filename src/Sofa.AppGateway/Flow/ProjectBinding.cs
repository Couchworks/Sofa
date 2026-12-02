using Sofa.Contracts.Flow;

namespace Sofa.AppGateway.Flow;

public sealed record ProjectBinding(
    Guid ConnectionId, string? RequestRepository, string? Label, IReadOnlyList<string>? CodeRepositories, bool? KeepsIssueState = null)
{
    public static RequestProviderBinding RequestsOf(ProjectBinding? binding) =>
        new(binding?.ConnectionId ?? Guid.Empty, binding?.RequestRepository ?? "", binding?.Label ?? "", binding?.KeepsIssueState ?? false);

    public static CodeProviderBinding CodeOf(ProjectBinding? binding) =>
        new(binding?.ConnectionId ?? Guid.Empty, binding?.CodeRepositories ?? []);
}
