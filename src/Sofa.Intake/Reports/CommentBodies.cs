using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Contracts.Knowledge;

namespace Sofa.Intake.Reports;

public static class CommentBodies
{
    public const string NoDetail = "_No detail._";

    private const int ShortCommit = 7;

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

    public static string ShowcaseReport(
        string workItemKey, string summary, ValidationGuide guide, IReadOnlyDictionary<string, Uri> uploadedScreenshots, Uri guideInSofa) =>
        $"""
        ### Showcase · {workItemKey}

        {Trimmed(summary)}

        {WhereItWasShown(guide)}

        {string.Join('\n', guide.Checks.Select((check, at) => CheckLine(check, at + 1, uploadedScreenshots)))}

        [See {workItemKey}'s Validation guide in Sofa]({guideInSofa})
        """;

    private static string WhereItWasShown(ValidationGuide guide) =>
        guide.PreviewAddress is { } address
            ? $"Shown in the Preview{OfCommit(guide.Commit)} at {address}."
            : $"No Preview{OfCommit(guide.Commit)} was seen, so the checks are shown from the code alone.";

    private static string OfCommit(string? commit) => commit is null ? "" : $" of {commit[..Math.Min(ShortCommit, commit.Length)]}";

    private static string CheckLine(ShowcaseCheck check, int number, IReadOnlyDictionary<string, Uri> uploadedScreenshots)
    {
        var criterion = $"{number}. **{Trimmed(check.Criterion)}**";
        return check.Screenshot switch
        {
            null => criterion,
            { } screenshot when uploadedScreenshots.TryGetValue(screenshot, out var uploaded) => $"{criterion}\n   ![{screenshot}]({uploaded})",
            { } screenshot => $"{criterion}\n   Its screenshot, {screenshot}, is seen in Sofa.",
        };
    }

    public static string MergeReport(string workItemKey, string pullRequestUrl, ValidationStanding? standing, string? acceptedBy, Uri inSofa) =>
        $"""
        ### Merged · {workItemKey}

        {pullRequestUrl} is merged, so {workItemKey} is done{StandingAfterTheMerge(workItemKey, standing, acceptedBy)}

        [See {workItemKey} in Sofa]({inSofa})
        """;

    private static string StandingAfterTheMerge(string workItemKey, ValidationStanding? standing, string? acceptedBy) => standing switch
    {
        ValidationStanding.Accepted => $", Accepted by {acceptedBy}.",
        ValidationStanding.Unverified => $", Unverified: it waits for a User to validate it in Sofa, and Accept it or file a Correction.",
        _ => ".",
    };

    public static string PublishReport(string workItemKey, string pullRequestUrl, IReadOnlyList<PublishedProposal> proposals, Uri inSofa) =>
        $"""
        ### Published · {workItemKey}

        What was accepted of {workItemKey}'s proposals is in the Project's Knowledge, merged with {pullRequestUrl}:

        {string.Join('\n', proposals.Select(p => $"- {Trimmed(p.Heading)}, in [{p.Path}]({p.Url})"))}

        [See {workItemKey} in Sofa]({inSofa})
        """;

    public static string ValidationReport(string workItemKey, ValidationReportKind kind, string head, string by, Uri guideInSofa, string? with = null,
        bool afterItsMerge = false) =>
        $"""
        ### {kind} · {workItemKey}

        {(with is null ? WhatTheValidationDid(workItemKey, kind, head, by, afterItsMerge) : WhatTheStacksValidationDid(workItemKey, kind, head, by, with))}

        [See {workItemKey}'s Validation guide in Sofa]({guideInSofa})
        """;

    private static string WhatTheValidationDid(string workItemKey, ValidationReportKind kind, string head, string by, bool afterItsMerge) => kind switch
    {
        ValidationReportKind.Accepted when afterItsMerge =>
            $"{by} accepted {workItemKey} at {head[..Math.Min(ShortCommit, head.Length)]}, which had already merged into the main branch Unverified.",
        ValidationReportKind.Accepted => $"{by} accepted {workItemKey} at {head[..Math.Min(ShortCommit, head.Length)]}, so Sofa merges it into the main branch.",
        _ => $"{by} withdrew the Accept of {workItemKey} at {head[..Math.Min(ShortCommit, head.Length)]} before its merge started.",
    };

    private static string WhatTheStacksValidationDid(string workItemKey, ValidationReportKind kind, string head, string by, string with) => kind switch
    {
        ValidationReportKind.Accepted =>
            $"{by} accepted {workItemKey} at {head[..Math.Min(ShortCommit, head.Length)]} with {with}, above it in its Stack, so it reaches the main branch in the merge of {with}'s pull request.",
        _ => $"The Accept of {workItemKey} at {head[..Math.Min(ShortCommit, head.Length)]} with {with}, above it in its Stack, no longer stands, so {workItemKey} waits for Validation again.",
    };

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

        Every child of {workItemKey} is merged into its Integration branch, {integrationBranch}: {Together(children)}. Its pull request to the main branch reaches it through Validation:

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

    public static string CorrectionTitle(string correctedKey, string whatToChange) =>
        $"Correction of {correctedKey}: {Trimmed(whatToChange).ReplaceLineEndings("\n").Split('\n')[0]}";

    public static string Correction(string whatToChange, IReadOnlyList<string> failedChecks, string requestUrl, string correctedKey, Uri inSofa) =>
        $"""
        {Trimmed(whatToChange)}
        {(failedChecks.Count == 0 ? "" : $"\nThe checks of its Validation guide that failed:\n\n{string.Join('\n', failedChecks.Select(check => $"- {check}"))}\n")}
        ---

        A Correction of {requestUrl}, {correctedKey}, filed in Sofa by a User who didn't accept it. It builds on that work, which it waits for, and never reaches the main branch before it.

        [See {correctedKey} in Sofa]({inSofa})
        """;

    private static string Quoted(string text) =>
        string.Join('\n', Trimmed(text).ReplaceLineEndings("\n").Split('\n').Select(line => line.Length == 0 ? ">" : $"> {line}"));

    private static string Trimmed(string text) => text.Trim();
}
