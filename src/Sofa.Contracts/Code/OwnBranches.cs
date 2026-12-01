namespace Sofa.Contracts.Code;

public static class OwnBranches
{
    public const string Prefix = "sofa/";

    public static string Of(string? workItemKey, Guid runId) =>
        workItemKey is { Length: > 0 } key ? $"{Prefix}{key}" : $"{Prefix}test-run-{runId:N}";
}
