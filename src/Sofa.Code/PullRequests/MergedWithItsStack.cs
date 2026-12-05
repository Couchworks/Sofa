namespace Sofa.Code.PullRequests;

public static class MergedWithItsStack
{
    public static string Comment(string workItemKey, string mergedWithKey, string mergedWithUrl) =>
        $"{workItemKey} was accepted with {mergedWithKey}, above it in its Stack, and reached the main branch in the merge of {mergedWithKey}'s pull request "
        + $"{mergedWithUrl}, which holds this pull request's work. Sofa closes this one, as it has nothing left to merge.";
}
