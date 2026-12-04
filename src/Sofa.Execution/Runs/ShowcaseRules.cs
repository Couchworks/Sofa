using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;

namespace Sofa.Execution.Runs;

public static class ShowcaseRules
{
    public static string? ProblemWithTheChecks(FinishRun finish, PhaseName phase, string? previewAddress)
    {
        var checks = finish.Checks ?? [];
        if (phase != PhaseName.Showcase)
        {
            return checks.Count == 0 ? null : "Only a Showcase lists checks; finish this Run without `checks`.";
        }

        if (checks.Count == 0)
        {
            return "A Showcase lists its checks in `checks`: one per acceptance criterion, each with its steps and its screenshot.";
        }

        if (checks.Count > ShowcaseLimits.MostChecks)
        {
            return $"A Showcase lists at most {ShowcaseLimits.MostChecks} checks; show the criteria that matter most.";
        }

        var attached = finish.AttachmentPaths.Select(RunRules.InTheWorkingDirectory).OfType<string>().ToHashSet(StringComparer.Ordinal);
        return checks.Select((check, index) => ProblemWith(check, index + 1, previewAddress is not null, attached)).FirstOrDefault(problem => problem is not null);
    }

    public static List<ShowcaseCheck>? ChecksOf(FinishRun finish) =>
        finish.Checks?
            .Select(c => c with
            {
                Criterion = c.Criterion.Trim(),
                Address = string.IsNullOrWhiteSpace(c.Address) ? null : c.Address.Trim(),
                Steps = [.. c.Steps.Select(step => step.Trim())],
                Screenshot = c.Screenshot is { } screenshot && RunRules.InTheWorkingDirectory(screenshot) is { } inside ? Path.GetFileName(inside) : null,
            })
            .ToList();

    private static string? ProblemWith(ShowcaseCheck check, int place, bool hasAPreview, IReadOnlySet<string> attached) =>
        string.IsNullOrWhiteSpace(check.Criterion) || check.Criterion.Trim().Length > ShowcaseLimits.LongestCriterion
            ? $"Check {place} needs its criterion, of 1 to {ShowcaseLimits.LongestCriterion} characters."
        : check.Address is { Length: > ShowcaseLimits.LongestAddress }
            ? $"Check {place}'s address has at most {ShowcaseLimits.LongestAddress} characters."
        : check.Steps is not { Count: > 0 } steps
            ? $"Check {place} has no steps: say what a User does in the Preview to see it, one step each."
        : steps.Count > ShowcaseLimits.MostSteps || steps.Any(step => string.IsNullOrWhiteSpace(step) || step.Trim().Length > ShowcaseLimits.LongestStep)
            ? $"Check {place} has 1 to {ShowcaseLimits.MostSteps} steps, each of 1 to {ShowcaseLimits.LongestStep} characters."
        : check.Screenshot is null
            ? hasAPreview ? $"Check {place}, {check.Criterion.Trim()}, has no screenshot: take one in the Preview, attach it and name its path in the check's `screenshot`." : null
        : RunRules.InTheWorkingDirectory(check.Screenshot) is not { } inside || !attached.Contains(inside)
            ? $"Check {place}'s screenshot, {check.Screenshot}, isn't among the attachments: attach it too."
        : null;
}
