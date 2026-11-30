using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;

namespace Sofa.Intake.Reports;

public static class CommentBodies
{
    public const string NoDetail = "_No detail._";

    public static string Report(PhaseName phase, string workItemKey, string summary, string detail, Uri inSofa) =>
        $"""
        ### {phase} · {workItemKey}

        {Trimmed(summary)}

        <details>
        <summary>Detail</summary>

        {(string.IsNullOrWhiteSpace(detail) ? NoDetail : Trimmed(detail))}

        </details>

        [See {workItemKey} in Sofa]({inSofa})
        """;

    public static string MergeReport(string workItemKey, string pullRequestUrl, Uri inSofa) =>
        $"""
        ### Merged · {workItemKey}

        {pullRequestUrl} is merged, so {workItemKey} is done.

        [See {workItemKey} in Sofa]({inSofa})
        """;

    public static string SplitReport(string workItemKey, IReadOnlyList<ChildInTheSplit> children, Uri inSofa) =>
        $"""
        ### Split · {workItemKey}

        The plan is approved, and {workItemKey} is split into {children.Count} child Work Items, each built and reviewed on its own:

        {string.Join('\n', children.Select(ChildLine))}

        [See {workItemKey} in Sofa]({inSofa})
        """;

    public static string IntegratedReport(string workItemKey, string integrationBranch, IReadOnlyList<string> children, string pullRequestUrl, Uri inSofa) =>
        $"""
        ### Integrated · {workItemKey}

        Every child of {workItemKey} is merged into its Integration branch, {integrationBranch}: {Together(children)}. Its pull request to the main branch waits for a User to merge it on GitHub:

        {pullRequestUrl}

        [See {workItemKey} in Sofa]({inSofa})
        """;

    private static string ChildLine(ChildInTheSplit child) =>
        child.BlockedBy.Count == 0
            ? $"- **{child.Key}** {Trimmed(child.Title)}"
            : $"- **{child.Key}** {Trimmed(child.Title)}, once {Together(child.BlockedBy)} {(child.BlockedBy.Count == 1 ? "is" : "are")} done";

    private static string Together(IReadOnlyList<string> keys) =>
        keys.Count == 1 ? keys[0] : $"{string.Join(", ", keys.Take(keys.Count - 1))} and {keys[^1]}";

    public static string Question(PhaseName phase, string workItemKey, string question, Uri inSofa) =>
        $"""
        ### Question from {phase} · {workItemKey}

        {Trimmed(question)}

        Reply on this issue to answer it. Sofa takes the first reply from someone with access to the Project, or answer it in Sofa's Inbox.

        [See {workItemKey} in Sofa]({inSofa})
        """;

    public static string QuestionAnsweredInSofa(PhaseName phase, string workItemKey, string question, string answer, Uri inSofa) =>
        $"""
        ### Question from {phase} · {workItemKey}

        {Trimmed(question)}

        **Answered in Sofa:**

        {Quoted(answer)}

        A reply here no longer answers it.

        [See {workItemKey} in Sofa]({inSofa})
        """;

    public static string FollowUp(string finding, string requestUrl, string workItemKey, Uri inSofa) =>
        $"""
        {Trimmed(finding)}

        ---

        A follow-up of {requestUrl}, from the Review of {workItemKey}. Sofa doesn't work on it until someone marks it for Sofa.

        [See {workItemKey} in Sofa]({inSofa})
        """;

    private static string Quoted(string text) =>
        string.Join('\n', Trimmed(text).ReplaceLineEndings("\n").Split('\n').Select(line => line.Length == 0 ? ">" : $"> {line}"));

    private static string Trimmed(string text) => text.Trim();
}
