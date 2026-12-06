namespace Sofa.Code.Publishes;

public static class PublishRules
{
    private const string Branches = "sofa/knowledge/";

    public static string BranchOf(Guid publishId) => $"{Branches}{publishId}";

    public static bool IsAPublishBranch(string branch) => branch.StartsWith(Branches, StringComparison.Ordinal);
}
