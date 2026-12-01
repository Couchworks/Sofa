using Sofa.Contracts.Code;

namespace Sofa.Flow.WorkItems;

public static class IntegrationBranches
{
    public static string Of(string rootKey) => OwnBranches.Prefix + rootKey;
}
