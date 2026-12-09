using System.Text.RegularExpressions;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using Sofa.Execution.Workers;

namespace Sofa.Execution.Runs;

public static partial class RunRules
{
    public const int LongestAttachmentPath = 500;

    public static string? ProblemWith(StartRun start) =>
        string.IsNullOrWhiteSpace(start.Brief) || start.Brief.Length > RunLimits.LongestBrief
            ? $"A Run's Brief has 1 to {RunLimits.LongestBrief} characters."
        : !Enum.IsDefined(start.Level) ? "A Run names its Agent's Level."
        : start.VendorOrder.Count == 0 && start.PinnedVendor is null ? "A Run names its Project's vendor order or the vendor it is pinned to."
        : start.RetryLimit is < 0 or > RunLimits.MostRetries ? $"A Run is retried 0 to {RunLimits.MostRetries} times."
        : start.RunId == Guid.Empty || start.AgentId == Guid.Empty || start.DelegatingUserId == Guid.Empty
            ? "A Run names itself, its Agent and its delegating User."
        : start.WorkItemKey is { } key && !WorkItemKey().IsMatch(key) ? $"A Work Item's key is its Project's key and a number, not '{key}'."
        : null;

    [GeneratedRegex("^[A-Z][A-Z0-9]{0,9}-[1-9][0-9]{0,9}$")]
    private static partial Regex WorkItemKey();

    public static string? ProblemWith(
        FinishRun finish,
        PhaseName phase,
        PatternStep step = PatternStep.Solo,
        IReadOnlyList<int>? findingsToSettle = null,
        string? previewAddress = null,
        bool keepsKnowledge = false) =>
        PhaseOutcomes.Named(phase, step, finish.Outcome) is null
            ? $"{OutcomesOf(phase, step)} are {string.Join(", ", PhaseOutcomes.Of(phase, step).Select(outcome => $"`{outcome.Name}`"))}; `{finish.Outcome}` is none of them."
        : string.IsNullOrWhiteSpace(finish.Contribution) || finish.Contribution.Length > RunLimits.LongestContribution
            ? $"A Contribution has 1 to {RunLimits.LongestContribution} characters of Markdown."
        : finish.AttachmentPaths.Count > RunLimits.MostAttachments
            ? $"A Contribution has at most {RunLimits.MostAttachments} attachments."
        : finish.AttachmentPaths.Select(ProblemWithAttachmentPath).FirstOrDefault(problem => problem is not null)
            ?? ProblemWithTheFindings(finish.Findings ?? [], phase, step)
            ?? ProblemWithTheSettlements(finish.Settlements ?? [], step, findingsToSettle ?? [])
            ?? ProblemWithTheChildren(finish.Children ?? [], phase, step)
            ?? ShowcaseRules.ProblemWithTheChecks(finish, phase, previewAddress)
            ?? ProblemWithTheProposals(finish.Proposals, phase, step, keepsKnowledge);

    public static bool WritesThePlan(PhaseName phase, PatternStep step) =>
        phase == PhaseName.Plan && step is PatternStep.Solo or PatternStep.Synthesis or PatternStep.Revision;

    private static string? ProblemWithTheChildren(IReadOnlyList<PlannedChild> children, PhaseName phase, PatternStep step) =>
        children.Count == 0 ? null
        : !WritesThePlan(phase, step) ? "Only a Run writing the plan in the Plan Phase lists its children; finish this Run without `children`."
        : PlannedChildren.ProblemWith(children);

    private static string? ProblemWithTheProposals(Proposals? proposals, PhaseName phase, PatternStep step, bool keepsKnowledge) =>
        ProposalRules.IsNone(proposals) ? null
        : !ProposalRules.MayPropose(phase, step) ? "Only a Spec or a Run writing the plan proposes decisions and Terms; finish this Run without `proposals`."
        : !keepsKnowledge ? "The Project keeps no Knowledge, so there is nowhere to propose decisions and Terms to; finish this Run without `proposals`."
        : ProposalRules.ProblemWith(proposals!);

    public static bool RaisesFindings(PhaseName phase, PatternStep step) => phase == PhaseName.Review && step is PatternStep.Panel or PatternStep.Solo;

    private static string? ProblemWithTheFindings(IReadOnlyList<RaisedFinding> findings, PhaseName phase, PatternStep step) =>
        findings.Count == 0 ? null
        : !RaisesFindings(phase, step) ? "Only a Reviewer's Run in the Review Phase raises Findings; finish this Run without `findings`."
        : findings.Count > FindingLimits.MostFindings ? $"A Review Run raises at most {FindingLimits.MostFindings} Findings; raise the ones that matter most."
        : findings.Select((finding, index) => ProblemWith(finding, index + 1)).FirstOrDefault(problem => problem is not null);

    private static string? ProblemWith(RaisedFinding finding, int place) =>
        string.IsNullOrWhiteSpace(finding.Title) || finding.Title.Trim().Length > FindingLimits.LongestTitle
            ? $"Finding {place} needs a title of 1 to {FindingLimits.LongestTitle} characters."
        : string.IsNullOrWhiteSpace(finding.Detail) || finding.Detail.Length > FindingLimits.LongestDetail
            ? $"Finding {place} needs its detail, of 1 to {FindingLimits.LongestDetail} characters of Markdown."
        : finding.File is { } file && (string.IsNullOrWhiteSpace(file) || file.Length > FindingLimits.LongestFile || file.Any(char.IsControl))
            ? $"Finding {place}'s file is a path of 1 to {FindingLimits.LongestFile} characters, or none."
        : (finding.FromLine ?? finding.ToLine) is not null && finding.File is null
            ? $"Finding {place} has lines but no file: name the file its lines are in, or give no lines."
        : finding.FromLine is < 1 || finding.ToLine is < 1 || finding.FromLine > finding.ToLine || (finding.FromLine is null && finding.ToLine is not null)
            ? $"Finding {place}'s lines run from its first line to its last, each 1 or more."
        : null;

    private static string? ProblemWithTheSettlements(IReadOnlyList<SettlementOfAFinding> settlements, PatternStep step, IReadOnlyList<int> findingsToSettle)
    {
        if (step != PatternStep.Triage)
        {
            return settlements.Count == 0 ? null : "Only the Lead's triage in the Review Phase settles Findings; finish this Run without `settlements`.";
        }

        if (settlements.FirstOrDefault(s => !findingsToSettle.Contains(s.Finding)) is { } unknown)
        {
            return $"This round has no Finding {unknown.Finding}; its Findings are {Together(findingsToSettle)}.";
        }

        if (settlements.GroupBy(s => s.Finding).FirstOrDefault(settled => settled.Count() > 1) is { } twice)
        {
            return $"Finding {twice.Key} is settled more than once.";
        }

        if (settlements.FirstOrDefault(s => Sofa.Contracts.Flow.Settlements.Named(s.As) is null) is { } unnamed)
        {
            return $"`{unnamed.As}` settles no Finding: settle Finding {unnamed.Finding} as `fix`, `follow-up` or `dismiss`.";
        }

        if (settlements.FirstOrDefault(s => string.IsNullOrWhiteSpace(s.Reason) || s.Reason.Length > FindingLimits.LongestReason) is { } unreasoned)
        {
            return $"Finding {unreasoned.Finding}'s settlement needs its reason, of 1 to {FindingLimits.LongestReason} characters.";
        }

        var unsettled = findingsToSettle.Where(number => settlements.All(s => s.Finding != number)).ToList();
        return unsettled.Count switch
        {
            0 => null,
            1 => $"Finding {unsettled[0]} is left unsettled: settle every Finding of the round, {Together(findingsToSettle)}, as `fix`, `follow-up` or `dismiss`.",
            _ => $"Findings {Together(unsettled)} are left unsettled: settle every Finding of the round, {Together(findingsToSettle)}, as `fix`, `follow-up` or `dismiss`.",
        };
    }

    private static string Together(IReadOnlyList<int> numbers) =>
        numbers.Count switch
        {
            0 => "none",
            1 => $"{numbers[0]}",
            _ => $"{string.Join(", ", numbers.Take(numbers.Count - 1))} and {numbers[^1]}",
        };

    private static string OutcomesOf(PhaseName phase, PatternStep step) => step switch
    {
        PatternStep.Comment => $"The Outcomes of a comment in the {phase} Phase's Discussion",
        PatternStep.Revision => $"The Outcomes of a revision in the {phase} Phase's Discussion",
        PatternStep.Triage => $"The Outcomes of the triage in the {phase} Phase",
        _ => $"The {phase} Phase's Outcomes",
    };

    public static string? ProblemWith(EndRunWithQuestion asked) =>
        string.IsNullOrWhiteSpace(asked.Question) || asked.Question.Trim().Length > RunLimits.LongestQuestion
            ? $"A Question has 1 to {RunLimits.LongestQuestion} characters."
        : asked.QuestionId == Guid.Empty ? "A Question has an id."
        : null;

    public static string? ProblemWithAttachmentPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length > LongestAttachmentPath || path.Any(char.IsControl))
        {
            return $"An attachment is named by its path, of 1 to {LongestAttachmentPath} characters.";
        }

        return InTheWorkingDirectory(path) is null
            ? $"Sofa attaches only files in your working directory, {WorkerCommand.WorkingDirectory}; {path} is not in it."
            : null;
    }

    public static string? InTheWorkingDirectory(string path)
    {
        var absolute = path.StartsWith('/') ? path : $"{WorkerCommand.WorkingDirectory}/{path}";
        var segments = new List<string>();
        foreach (var segment in absolute.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            switch (segment)
            {
                case ".":
                    continue;
                case "..":
                    if (segments.Count == 0)
                    {
                        return null;
                    }

                    segments.RemoveAt(segments.Count - 1);
                    continue;
                default:
                    segments.Add(segment);
                    continue;
            }
        }

        var normalized = "/" + string.Join('/', segments);
        return normalized.StartsWith(WorkerCommand.WorkingDirectory + "/", StringComparison.Ordinal) ? normalized : null;
    }

    public static string WhyItCannotEnd(Run run) => $"The Run has already ended: it is {run.State}.";

    public static string WhyItIsNotRetried(Run run) => run.RetriedBy is { } retriedBy
        ? $"The Run was already retried, as Run {retriedBy}."
        : $"Only a Run that failed, was lost, was refused or was stopped is retried; this one is {run.State}.";

    public static List<SettlementOfAFinding>? SettlementsOf(FinishRun finish) =>
        finish.Settlements?
            .Select(s => s with { As = Settlements.NameOf(Settlements.Named(s.As)!.Value), Reason = s.Reason.Trim() })
            .OrderBy(s => s.Finding)
            .ToList();

    public static List<PlannedChild>? ChildrenOf(FinishRun finish) =>
        finish.Children?
            .Select(c => c with
            {
                Title = c.Title.Trim(),
                Covers = c.Covers.Trim(),
                AcceptanceCriteria = [.. c.Criteria.Select(criterion => criterion.Trim())],
                BlockedBy = [.. c.Blockers.Distinct().Order()],
            })
            .ToList();

    public static Proposals? ProposalsOf(FinishRun finish) =>
        ProposalRules.IsNone(finish.Proposals) ? null : ProposalRules.Trimmed(finish.Proposals!);
}
